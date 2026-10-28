using System.IO;
using System.Linq;
using Lumo.Game.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lumo.Editor
{
    /// <summary>Builds the Faz 1 gray-box scene with every level under Assets/Levels assigned.</summary>
    public static class GrayboxSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Graybox.unity";

        [MenuItem("Lumo/Graybox/Create Level Scene")]
        static void Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var levels = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Levels" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".json"))
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();

            var view = new GameObject("LevelView").AddComponent<LevelView>();
            var so = new SerializedObject(view);
            var prop = so.FindProperty("levels");
            prop.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Graybox] {ScenePath} created with {levels.Length} levels. Press Play.");
        }
    }
}
