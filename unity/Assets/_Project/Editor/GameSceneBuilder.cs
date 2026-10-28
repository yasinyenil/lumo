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
    /// Builds the game scene: a camera, the UI Toolkit panel (landscape, with the default runtime theme), GameApp
    /// with every level, string table and the Lumo.uss style sheet assigned, and landscape-only player settings.
    /// Run it again after adding levels or tables.
    /// </summary>
    public static class GameSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        const string UiFolder = "Assets/_Project/UI";
        const string ThemePath = UiFolder + "/LumoTheme.tss";
        const string PanelPath = UiFolder + "/LumoPanel.asset";
        const string StylePath = UiFolder + "/Lumo.uss";

        [MenuItem("Lumo/Game/Create Game Scene")]
        public static void Create()
        {
            // The new scene first: opening it in Single mode unloads unused assets, so a PanelSettings loaded
            // before it would be a destroyed object and get saved as a null reference.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            PanelSettingsAsset();
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                Debug.LogError($"[Lumo] Could not load {PanelPath}; the game scene was not created.");
                return;
            }

            var go = new GameObject("Lumo");
            var doc = go.AddComponent<UIDocument>();
            var docSo = new SerializedObject(doc);
            docSo.FindProperty("m_PanelSettings").objectReferenceValue = panel;
            docSo.ApplyModifiedPropertiesWithoutUndo();
            if (doc.panelSettings == null)
            {
                Debug.LogError("[Lumo] Panel Settings could not be assigned to the UIDocument; the game scene was not saved.");
                return;
            }
            var app = go.AddComponent<GameApp>();

            var so = new SerializedObject(app);
            int levelCount = Assign(so.FindProperty("levels"), "t:TextAsset", "Assets/Levels", ".json");
            int tableCount = Assign(so.FindProperty("tables"), "t:TextAsset", "Assets/Localization/Tables", ".txt");
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (style == null) Debug.LogError($"[Lumo] Could not load {StylePath}; the game will run unstyled.");
            so.FindProperty("styleSheet").objectReferenceValue = style;
            so.ApplyModifiedPropertiesWithoutUndo();
            Landscape();
            if (levelCount == 0 || tableCount == 0)
                Debug.LogError($"[Lumo] Found {levelCount} levels and {tableCount} string tables; expected both. Check Assets/Levels and Assets/Localization/Tables.");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            // The game scene first, so a build starts the game; the gray-box scene stays available for level tests.
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Debug.Log($"[Lumo] {ScenePath} created with {levelCount} levels, {tableCount} string tables, theme " +
                      $"{(panel.themeStyleSheet != null ? AssetDatabase.GetAssetPath(panel.themeStyleSheet) : "MISSING")}. Press Play.");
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

        /// <summary>The game is landscape only (docs/08): rays, mirrors and targets fit side by side.</summary>
        static void Landscape()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        /// <summary>Panel settings for a landscape phone (1920×1080 reference, scaled by height) with Unity's runtime theme.</summary>
        static PanelSettings PanelSettingsAsset()
        {
            Directory.CreateDirectory(UiFolder);

            // Prefer a runtime theme Unity itself created in this project (Create > UI Toolkit > Panel Settings),
            // otherwise write the same one-line default theme.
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
            if (theme == null) Debug.LogWarning($"[Lumo] Could not load the UI theme at {themePath}; text still shows with the built-in font.");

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
