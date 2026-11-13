using System.IO;
using System.Linq;
using Lumo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumo.Editor
{
    /// <summary>
    /// Builds the game scene: URP and platform setup, the low-poly archipelago (WorldBuilder), cameras, the UI Toolkit
    /// panel with GameApp (every level, string table and the Lumo.uss style sheet assigned) and the puzzle manager,
    /// then bakes lighting and occlusion. Run it again after adding levels or tables.
    /// Batch mode: Unity -batchmode -projectPath unity -executeMethod Lumo.Editor.GameSceneBuilder.CreateCli -quit
    /// </summary>
    public static class GameSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        const string UiFolder = "Assets/_Project/UI";
        const string ThemePath = UiFolder + "/LumoTheme.tss";
        const string PanelPath = UiFolder + "/LumoPanel.asset";
        internal const string StylePath = UiFolder + "/Lumo.uss";

        [MenuItem("Lumo/Game/Create Game Scene (build + bake)")]
        public static void Create() => Build(bake: true);

        [MenuItem("Lumo/Game/Create Game Scene (no bake, quick)")]
        public static void CreateQuick() => Build(bake: false);

        public static void CreateCli()
        {
            Build(bake: !System.Environment.GetCommandLineArgs().Contains("-noBake"));
        }

        static void Build(bool bake)
        {
            RenderingSetup.Apply();

            // The new scene first: opening it in Single mode unloads unused assets, so assets loaded before it
            // would be destroyed objects and get saved as null references.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kit = WorldBuilder.Kit();
            var built = WorldBuilder.Populate(kit);

            PanelSettingsAsset();
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                Debug.LogError($"[Lumo] Could not load {PanelPath}; the game scene was not created.");
                return;
            }

            var go = new GameObject("UI");
            var doc = go.AddComponent<UIDocument>();
            var docSo = new SerializedObject(doc);
            docSo.FindProperty("m_PanelSettings").objectReferenceValue = panel;
            docSo.ApplyModifiedPropertiesWithoutUndo();
            var app = go.AddComponent<GameApp>();

            var so = new SerializedObject(app);
            int levelCount = Assign(so.FindProperty("levels"), "t:TextAsset", "Assets/Levels", ".json");
            int tableCount = Assign(so.FindProperty("tables"), "t:TextAsset", "Assets/Localization/Tables", ".txt");
            so.FindProperty("styleSheet").objectReferenceValue = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            so.FindProperty("world").objectReferenceValue = built.World;
            so.FindProperty("cameras").objectReferenceValue = built.Cameras;
            so.FindProperty("puzzle").objectReferenceValue = built.Puzzle;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (levelCount == 0 || tableCount == 0)
                Debug.LogError($"[Lumo] Found {levelCount} levels and {tableCount} string tables; expected both.");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            // The game scene first, so a build starts the game; the gray-box scene stays available for level tests.
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            if (bake)
            {
                WorldBuilder.Bake();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Lumo] {ScenePath} created with {levelCount} levels, {tableCount} string tables{(bake ? ", lighting baked" : "")}. Press Play.");
        }

        static int Assign(SerializedProperty prop, string filter, string folder, string extension)
        {
            var assets = AssetDatabase.FindAssets(filter, new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(extension))
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();
            prop.arraySize = assets.Length;
            for (int i = 0; i < assets.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
            return assets.Length;
        }

        /// <summary>Panel settings for a landscape phone (1920×1080 reference, scaled by height) with Unity's runtime theme.</summary>
        internal static PanelSettings PanelSettingsAsset()
        {
            Directory.CreateDirectory(UiFolder);
            var existing = AssetDatabase.FindAssets("t:ThemeStyleSheet")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("UnityDefaultRuntimeTheme.tss"));
            string themePath = existing ?? ThemePath;
            if (existing == null && !File.Exists(ThemePath))
            {
                File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceSynchronousImport);
            }
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f;
            panel.clearColor = false;
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
            return panel;
        }
    }
}
