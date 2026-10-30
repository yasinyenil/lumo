using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lumo.Editor
{
    /// <summary>
    /// The mobile rendering setup from the 3D brief (docs/06 "Görüntü hattı"): URP with Low / Medium / High quality
    /// levels, shadows off, Vulkan on Android, Metal on iOS, ASTC textures, linear color, landscape.
    /// Idempotent: running it again updates the same assets.
    /// </summary>
    public static class RenderingSetup
    {
        const string Folder = "Assets/_Project/Rendering";

        [MenuItem("Lumo/Setup/URP, Quality and Platforms")]
        public static void Apply()
        {
            Directory.CreateDirectory(Folder);
            // Lighthouse lamps are the only additional lights: per vertex on Low, at most two per object on Medium.
            var low = Pipeline("Low", renderScale: 0.75f, msaa: 1, hdr: false, lightsPerPixel: false, lightsPerObject: 2);
            var medium = Pipeline("Medium", renderScale: 0.9f, msaa: 2, hdr: true, lightsPerPixel: true, lightsPerObject: 2);
            var high = Pipeline("High", renderScale: 1f, msaa: 4, hdr: true, lightsPerPixel: true, lightsPerObject: 4);
            GraphicsSettings.defaultRenderPipeline = medium;
            Quality(new[] { ("Low", low, 0), ("Medium", medium, 2), ("High", high, 4) });
            Platforms();
            AssetDatabase.SaveAssets();
            Debug.Log("[Lumo] URP (Low/Medium/High), Vulkan/Metal, ASTC, linear color and landscape are set.");
        }

        static UniversalRenderPipelineAsset Pipeline(string name, float renderScale, int msaa, bool hdr, bool lightsPerPixel, int lightsPerObject)
        {
            string path = $"{Folder}/Lumo_URP_{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(data, $"{Folder}/Lumo_URP_{name}_Renderer.asset");
                asset = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.renderScale = renderScale;
            asset.msaaSampleCount = msaa;
            asset.supportsHDR = hdr;
            asset.shadowDistance = 0f;
            // No shadows on phones (docs/06): the property is read-only, the serialized field is not.
            var so = new SerializedObject(asset);
            var shadows = so.FindProperty("m_MainLightShadowsSupported");
            if (shadows != null) shadows.boolValue = false;
            var lightsMode = so.FindProperty("m_AdditionalLightsRenderingMode");
            if (lightsMode != null) lightsMode.intValue = (int)(lightsPerPixel ? LightRenderingMode.PerPixel : LightRenderingMode.PerVertex);
            var lightsLimit = so.FindProperty("m_AdditionalLightsPerObjectLimit");
            if (lightsLimit != null) lightsLimit.intValue = lightsPerObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            asset.supportsCameraDepthTexture = false;
            asset.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Exactly three quality levels; phones start on Medium, desktop on High.</summary>
        static void Quality((string name, UniversalRenderPipelineAsset pipeline, int aa)[] levels)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var list = so.FindProperty("m_QualitySettings");
            if (list.arraySize == 0) list.InsertArrayElementAtIndex(0);
            while (list.arraySize < levels.Length) list.InsertArrayElementAtIndex(list.arraySize - 1);
            while (list.arraySize > levels.Length) list.DeleteArrayElementAtIndex(list.arraySize - 1);
            for (int i = 0; i < levels.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = levels[i].name;
                Set(e, "customRenderPipeline", levels[i].pipeline);
                SetInt(e, "shadows", 0);
                SetInt(e, "antiAliasing", 0);
                SetInt(e, "vSyncCount", 0);
                SetInt(e, "anisotropicTextures", i == 0 ? 0 : 1);
                SetBool(e, "realtimeReflectionProbes", false);
                SetBool(e, "softParticles", false);
            }
            var defaults = so.FindProperty("m_PerPlatformDefaultQuality");
            if (defaults != null)
                for (int i = 0; i < defaults.arraySize; i++)
                {
                    var pair = defaults.GetArrayElementAtIndex(i);
                    var platform = pair.FindPropertyRelative("first").stringValue;
                    pair.FindPropertyRelative("second").intValue = platform == "Standalone" || platform == "Server" ? 2 : 1;
                }
            so.FindProperty("m_CurrentQuality").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(SerializedProperty e, string name, Object value)
        {
            var p = e.FindPropertyRelative(name);
            if (p != null) p.objectReferenceValue = value;
        }

        static void SetInt(SerializedProperty e, string name, int value)
        {
            var p = e.FindPropertyRelative(name);
            if (p == null) return;
            if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value != 0;
            else if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = value;
            else p.intValue = value;
        }

        static void SetBool(SerializedProperty e, string name, bool value)
        {
            var p = e.FindPropertyRelative(name);
            if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value;
        }

        static void Platforms()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            // iOS settings only when the iOS module is installed (it is not on Windows machines without it).
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            }
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }
    }
}
