using System.Collections.Generic;
using System.IO;
using Lumo.Game.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lumo.Editor
{
    /// <summary>
    /// Builds the low-poly archipelago into the open scene (docs/06 "Sahne yapısı"): the shared kit (palette atlas,
    /// materials), seven islands each as Environment / Puzzle / Lighting / Life / Fog, the sea, a baked sun, light
    /// probes, Cinemachine cameras and a light post-processing volume. Island meshes are saved as assets with
    /// lightmap UVs, marked static and baked; corals are GPU-instanced instead of batched.
    /// </summary>
    public static class WorldBuilder
    {
        const string Root = "Assets/_Project/World";
        const string Generated = Root + "/Generated";

        const StaticEditorFlags Static = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                         StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        const StaticEditorFlags Instanced = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic;

        public sealed class Built
        {
            public WorldDirector World;
            public MobileCameraController Cameras;
            public PuzzleManager Puzzle;
            public Camera Camera;
            public WorldKit Kit;
        }

        // -------------------------------------------------------------------------------------------------- Kit

        public static WorldKit Kit()
        {
            Directory.CreateDirectory(Root);
            var atlas = Atlas("Palette", faded: false);
            var faded = Atlas("PaletteFaded", faded: true);
            var kit = AssetDatabase.LoadAssetAtPath<WorldKit>(Root + "/WorldKit.asset");
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<WorldKit>();
                AssetDatabase.CreateAsset(kit, Root + "/WorldKit.asset");
            }
            kit.atlas = Mat("Atlas", Lit(), m => Textured(m, atlas));
            kit.atlasFaded = Mat("AtlasFaded", Lit(), m => Textured(m, faded));
            kit.tint = Mat("Tint", Lit(), m => m.SetFloat("_Smoothness", 0.35f));
            kit.tintTransparent = Mat("TintTransparent", Lit(), m => Transparent(m, additive: false));
            kit.glow = Mat("Glow", Lit(), m =>
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", Color.white * 1.6f);
            });
            kit.beam = Mat("Beam", Shader.Find("Universal Render Pipeline/Particles/Unlit"), m => Transparent(m, additive: true));
            kit.water = Mat("Water", Lit(), m =>
            {
                Transparent(m, additive: false);
                m.SetColor("_BaseColor", new Color(0.33f, 0.80f, 0.86f, 0.82f));
                m.SetFloat("_Smoothness", 0.85f);
                m.EnableKeyword("_SPECULAR_COLOR");
                m.SetColor("_SpecColor", new Color(1f, 0.95f, 0.9f));
            });
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            return kit;
        }

        static Shader Lit() => Shader.Find("Universal Render Pipeline/Simple Lit");

        static Texture2D Atlas(string name, bool faded)
        {
            string path = $"{Root}/{name}.png";
            File.WriteAllBytes(path, Pal.BuildAtlas(faded).EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.sRGBTexture = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string name, Shader shader, System.Action<Material> setup)
        {
            string path = $"{Root}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.enableInstancing = true;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Textured(Material m, Texture2D tex)
        {
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
        }

        static void Transparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        // -------------------------------------------------------------------------------------------------- Meshes

        static readonly Dictionary<string, Mesh> Saved = new Dictionary<string, Mesh>();

        /// <summary>Saves a generated mesh as an asset (with lightmap UVs when it is baked) and returns the asset.</summary>
        static Mesh Save(string key, Mesh mesh, bool lightmapped)
        {
            if (Saved.TryGetValue(key, out var existing) && existing != null) return existing;
            if (lightmapped) Unwrapping.GenerateSecondaryUVSet(mesh);
            string path = $"{Generated}/{key}.asset";
            AssetDatabase.CreateAsset(mesh, path);
            Saved[key] = mesh;
            return mesh;
        }

        static GameObject Model(string name, Transform parent, Mesh mesh, Material mat, Vector3 local, float yaw, float scale, StaticEditorFlags flags)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            return go;
        }

        static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static (Mesh mesh, bool instanced) PropMesh(PropKind kind, int variant)
        {
            switch (kind)
            {
                case PropKind.Coral:
                    int color = variant == 0 ? Pal.CoralRed : variant == 1 ? Pal.CoralPink : Pal.CoralPurple;
                    return (Save($"Coral{variant}", Props.Coral(variant, color), true), true);
                case PropKind.Palm: return (Save($"Palm{variant}", Props.Palm(variant), true), false);
                case PropKind.Shell: return (Save("Shell", Props.Shell(0), true), true);
                case PropKind.Pumpkin: return (Save($"Pumpkin{variant}", Props.Pumpkin(variant), true), true);
                case PropKind.Windmill: return (Save("Windmill", Props.Windmill(), true), false);
                case PropKind.RoundTree: return (Save($"RoundTree{variant}", Props.RoundTree(variant, variant == 2 ? Pal.LeafDark : Pal.Leaf), true), true);
                case PropKind.Cactus: return (Save("Cactus", Props.Cactus(0), true), true);
                case PropKind.Dune: return (Save($"Dune{variant}", Props.Dune(variant), true), false);
                case PropKind.Mailbox: return (Save("Mailbox", Props.Mailbox(), true), false);
                case PropKind.Pine: return (Save("Pine", Props.Pine(0), true), true);
                case PropKind.IceChunk: return (Save($"Ice{variant}", Props.IceChunk(variant), true), true);
                case PropKind.SnowMound: return (Save($"Snow{variant}", Props.SnowMound(variant), true), false);
                case PropKind.Crystal: return (Save($"Crystal{variant}", Props.Crystal(variant), true), true);
                case PropKind.CaveRock: return (Save($"CaveRock{variant}", Props.Rock(50 + variant, 1.2f, Pal.CaveRock, Pal.Navy), true), true);
                case PropKind.ClockTower: return (Save("ClockTower", Props.ClockTower(), true), false);
                case PropKind.Flower: return (Save($"Flower{variant}", Props.Flower(variant, variant == 0 ? Pal.FlowerPink : variant == 1 ? Pal.FlowerYellow : Pal.CoralRed), false), true);
                default: return (Save($"Rock{variant}", Props.Rock(variant, 0.9f, Pal.Rock, Pal.Moss), true), true);
            }
        }

        // -------------------------------------------------------------------------------------------------- Scene

        /// <summary>Builds the world into the active scene and returns the pieces the game wires to.</summary>
        public static Built Populate(WorldKit kit)
        {
            Saved.Clear();
            SavedMaterials.Clear();
            if (AssetDatabase.IsValidFolder(Generated)) AssetDatabase.DeleteAsset(Generated);
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();

            var world = Node("World", null);
            var director = world.AddComponent<WorldDirector>();

            var sea = Model("Sea", world.transform, Save("Sea", SeaMesh(), false), kit.water, new Vector3(0f, -0.55f, 0f), 0f, 1f, 0);
            sea.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;

            var sun = Node("Sun", world.transform).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Baked;
            sun.color = new Color(1f, 0.93f, 0.84f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            var islands = new List<IslandProgress>();
            var fish = new List<Transform>();
            foreach (var d in IslandDesign.All) islands.Add(Island(d, world.transform, kit, fish));
            director.Setup(kit, islands.ToArray(), sea.transform, fish.ToArray(), Shore(world.transform, kit), NightVolume(), ColorVisionVolumes());

            var built = new Built { World = director, Kit = kit };
            Cameras(built);
            Post();
            Environment();

            var managers = Node("Managers", null);
            built.Puzzle = managers.AddComponent<PuzzleManager>();
            built.Puzzle.Setup(director, built.Camera);
            return built;
        }

        static IslandProgress Island(IslandDesign d, Transform parent, WorldKit kit, List<Transform> fish)
        {
            var root = Node($"Island{d.Island:00}_{d.Name}", parent);
            root.transform.position = d.Position;
            var progress = root.AddComponent<IslandProgress>();
            var env = Node("Environment", root.transform).transform;
            var renderers = new List<Renderer>();

            var ground = Model("Ground", env, Save($"{d.Name}_Ground", Props.Ground(d.Island * 13, d.Top, d.Rim, d.Cliff, d.Beach), true), kit.atlasFaded,
                Vector3.zero, 0f, 1f, Static);
            var collider = ground.AddComponent<MeshCollider>();
            collider.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            renderers.Add(ground.GetComponent<Renderer>());

            float GroundY(Vector3 local)
            {
                var from = root.transform.TransformPoint(local) + Vector3.up * 20f;
                return collider.Raycast(new Ray(from, Vector3.down), out var hit, 40f) ? root.transform.InverseTransformPoint(hit.point).y : 0f;
            }

            // The lighthouse stands behind the board, on the hill.
            var lhPos = new Vector3(0f, 0f, Props.PlateauRadius + 1.4f);
            lhPos.y = GroundY(lhPos) - 0.1f;
            var lighthouse = Model("Lighthouse", env, Save($"Lighthouse{d.Island}", Props.Lighthouse(d.Band), true), kit.atlasFaded, lhPos, 0f, 1.1f, Static);
            renderers.Add(lighthouse.GetComponent<Renderer>());
            var lamp = Model("LampRoom", lighthouse.transform, Save("LampRoom", Props.LampRoom(), false), kit.glow,
                new Vector3(0f, Props.LampHeight, 0f), 0f, 1f, StaticEditorFlags.OccludeeStatic);

            Transform spinner = null;
            var groups = new Dictionary<PropKind, Transform>();
            foreach (var spot in d.Spots(d.Props, 0))
            {
                var (mesh, instanced) = PropMesh(spot.Kind, spot.Variant);
                if (!groups.TryGetValue(spot.Kind, out var group)) groups[spot.Kind] = group = Node(spot.Kind + "s", env).transform;
                var at = spot.Position;
                at.y = GroundY(at) - 0.05f;
                var go = Model(spot.Kind.ToString(), group, mesh, kit.atlasFaded, at, spot.Yaw, spot.Scale, instanced ? Instanced : Static);
                renderers.Add(go.GetComponent<Renderer>());
                if (spot.Kind == PropKind.Windmill)
                {
                    go.transform.localRotation = Quaternion.LookRotation(-at.normalized);
                    var blades = Model("Blades", go.transform, Save("Blades", Props.WindmillBlades(), false), kit.atlasFaded,
                        new Vector3(0f, 2.3f, -0.95f), 0f, 1f, 0);
                    renderers.Add(blades.GetComponent<Renderer>());
                    spinner = blades.transform;
                }
                if (spot.Kind == PropKind.ClockTower || spot.Kind == PropKind.Mailbox)
                    go.transform.localRotation = Quaternion.LookRotation(-new Vector3(at.x, 0f, at.z).normalized);
            }

            // A crab waits by the board on Red Coral (sahne 1.2) — decoration that cheers when the lamp burns.
            if (d.Island == 1)
            {
                var crabAt = new Vector3(-6.6f, 0f, -4.6f);
                Model("Crab", env, Save("Crab", Props.Crab(), false), kit.atlas, crabAt, 30f, 1.1f, 0).GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            }

            var life = Node("Life", root.transform);
            foreach (var spot in d.Spots(d.Life, 1))
            {
                var at = spot.Position * 0.97f;
                at.y = GroundY(at) - 0.02f;
                var go = Model("Flower", life.transform, PropMesh(PropKind.Flower, spot.Variant).mesh, kit.atlas, at, spot.Yaw, 1.4f, 0);
                go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            }
            var swim = Node("Fish", life.transform).transform;
            for (int f = 0; f < 3; f++)
            {
                float a = f * 120f * Mathf.Deg2Rad;
                var go = Model("Fish", swim, Save($"Fish{f}", Props.Fish(f == 1 ? Pal.IceDeep : Pal.Orange), false), kit.atlas,
                    new Vector3(Mathf.Cos(a) * 14.5f, -0.75f, Mathf.Sin(a) * 14.5f), -a * Mathf.Rad2Deg, 1.3f, 0);
                go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            }
            fish.Add(swim);
            life.SetActive(false);

            var fog = Node("Fog", root.transform);
            var fogMat = kit.Colored(kit.tintTransparent, new Color(0.86f, 0.87f, 0.92f, 0.55f));
            fogMat = SaveMaterial(fogMat, "Fog");
            for (int f = 0; f < 10; f++)
            {
                float a = (f * 36f + 10f) * Mathf.Deg2Rad;
                Model("Puff", fog.transform, Save($"Fog{f % 3}", Props.FogPuff(f % 3), false), fogMat,
                    new Vector3(Mathf.Cos(a) * 12.5f, 0.2f, Mathf.Sin(a) * 12.5f), f * 40f, 3.2f, 0);
            }

            var puzzle = Node("Puzzle", root.transform);
            puzzle.transform.localPosition = new Vector3(0f, 0.01f, 0f);

            var lighting = Node("Lighting", root.transform).transform;
            var lhLight = Node("Lighthouse Light", lighting).AddComponent<Light>();
            lhLight.type = LightType.Point;
            lhLight.lightmapBakeType = LightmapBakeType.Mixed;
            lhLight.range = 16f;
            lhLight.color = new Color(1f, 0.85f, 0.55f);
            lhLight.intensity = 0f;
            lhLight.shadows = LightShadows.None;
            lhLight.transform.localPosition = lhPos + Vector3.up * (Props.LampHeight * 1.1f + 0.5f);
            var probes = Node("Light Probes", lighting).AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            foreach (float y in new[] { 0.5f, 2.5f })
                points.Add(new Vector3(x * 3.2f, y, z * 2.4f));
            points.Add(lhPos + Vector3.up * 2f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                points.Add(new Vector3(Mathf.Cos(a) * 14f, -0.2f, Mathf.Sin(a) * 14f));
            }
            probes.probePositions = points.ToArray();

            progress.Setup(d.Island, kit, renderers.ToArray(), lamp.GetComponent<Renderer>(), lhLight, life, fog, puzzle.transform, spinner);
            return progress;
        }

        /// <summary>
        /// Lumo's shore (docs/12): a sandy island west of Red Coral, where the archipelago's S begins. Palms, rocks and
        /// shells on the rim, the old broken lamp Lumo was born from (docs/02 CIN_00), Lumo's spot in the middle and
        /// eight decoration spots in a ring around it. ShoreView puts Lumo and the decorations on it at runtime.
        /// </summary>
        static ShoreView Shore(Transform parent, WorldKit kit)
        {
            var design = new IslandDesign
            {
                Island = 0, Name = "Shore", Top = Pal.Sand, Rim = Pal.SandDark, Cliff = Pal.Rock, Beach = Pal.Sand,
                Props = new[] { (PropKind.Palm, 3), (PropKind.Rock, 3), (PropKind.Shell, 4) },
            };
            var root = Node("Shore", parent);
            root.transform.position = design.Position;
            var env = Node("Environment", root.transform).transform;

            var ground = Model("Ground", env, Save("Shore_Ground", Props.Ground(5, design.Top, design.Rim, design.Cliff, design.Beach), true), kit.atlas,
                Vector3.zero, 0f, 1f, Static);
            var collider = ground.AddComponent<MeshCollider>();
            collider.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();

            float GroundY(Vector3 local)
            {
                var from = root.transform.TransformPoint(local) + Vector3.up * 20f;
                return collider.Raycast(new Ray(from, Vector3.down), out var hit, 40f) ? root.transform.InverseTransformPoint(hit.point).y : 0f;
            }

            foreach (var spot in design.Spots(design.Props, 0))
            {
                var (mesh, instanced) = PropMesh(spot.Kind, spot.Variant);
                var at = spot.Position;
                at.y = GroundY(at) - 0.05f;
                Model(spot.Kind.ToString(), env, mesh, kit.atlas, at, spot.Yaw, spot.Scale, instanced ? Instanced : Static);
            }

            // The broken lamp Lumo came from, half sunk in the sand behind its spot.
            var lampAt = new Vector3(1.6f, 0f, 2.4f);
            lampAt.y = GroundY(lampAt) + 0.15f;
            var oldLamp = Model("Old Lamp", env, Save("LampRoom", Props.LampRoom(), false), kit.atlas, lampAt, 30f, 0.55f, Static);
            oldLamp.transform.localRotation = Quaternion.Euler(0f, 30f, 78f);

            var lumo = Node("Lumo Spot", root.transform).transform;
            lumo.localPosition = new Vector3(0f, GroundY(Vector3.zero) + 0.02f, 0.4f);

            var spots = new List<Transform>();
            for (int i = 0; i < Lumo.Core.Shore.Slots; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 4.3f, 0f, Mathf.Sin(a) * 3.6f + 0.4f);
                at.y = GroundY(at) + 0.02f;
                var slot = Node($"Spot {i + 1}", root.transform);
                slot.transform.localPosition = at;
                var box = slot.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.6f, 0f);
                box.size = new Vector3(1.6f, 1.2f, 1.6f);
                spots.Add(slot.transform);
            }

            var probes = Node("Light Probes", root.transform).AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
            foreach (float y in new[] { 0.5f, 2.5f })
                points.Add(new Vector3(x * 2.8f, y, z * 2.4f));
            probes.probePositions = points.ToArray();

            var view = root.AddComponent<ShoreView>();
            view.Setup(kit, spots.ToArray(), lumo);
            return view;
        }

        static readonly Dictionary<string, Material> SavedMaterials = new Dictionary<string, Material>();

        /// <summary>Saves a material once per build; islands share it (a second save would orphan the first).</summary>
        static Material SaveMaterial(Material m, string name)
        {
            if (SavedMaterials.TryGetValue(name, out var existing) && existing != null) return existing;
            string path = $"{Generated}/{name}.mat";
            var copy = new Material(m);
            AssetDatabase.CreateAsset(copy, path);
            SavedMaterials[name] = copy;
            return copy;
        }

        static Mesh SeaMesh()
        {
            var k = new MeshKit();
            k.Disc(Vector3.zero, 420f, 32, Pal.White);
            return k.Build("Sea");
        }

        static void Cameras(Built built)
        {
            var root = Node("Cameras", null);
            var camGo = Node("Main Camera", root.transform);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 900f;
            cam.allowMSAA = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = false;
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.1f);
            camGo.AddComponent<AudioListener>();

            CinemachineCamera Vcam(string name)
            {
                var c = Node(name, root.transform).AddComponent<CinemachineCamera>();
                var lens = c.Lens;
                lens.FieldOfView = 35f;
                lens.NearClipPlane = 0.3f;
                lens.FarClipPlane = 900f;
                c.Lens = lens;
                return c;
            }

            var controller = root.AddComponent<MobileCameraController>();
            controller.Setup(cam, Vcam("CM Overview"), Vcam("CM Island"), Vcam("CM Puzzle"));
            built.Cameras = controller;
            built.Camera = cam;
        }

        static void Post()
        {
            string path = $"{Root}/LumoPost.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.65f);
            // Soft glow only: starting from a quarter-size image with fewer passes is the cheap path on phone GPUs.
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(5);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(8f);
            color.postExposure.Override(-0.1f);
            color.contrast.Override(14f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);

            var volume = Node("Post", null).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>
        /// The night look for Gece Bulmacaları: a second global volume, weight 0 until a night level starts. Darker and
        /// bluer, a stronger vignette; lit lamps and Lumo glow brighter against it through the bloom.
        /// </summary>
        static Volume NightVolume()
        {
            string path = $"{Root}/LumoNight.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(-1.3f);
            color.saturation.Override(-22f);
            color.colorFilter.Override(new Color(0.62f, 0.7f, 1f));
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.38f);
            vignette.color.Override(new Color(0.05f, 0.06f, 0.16f));
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);

            var volume = Node("Night", null).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>
        /// Color correction for color-blind players (docs/08), one global volume per type, weight 0 until chosen in the
        /// settings. Each is a "daltonize" channel mixer: the colors a type cannot tell apart are shifted into channels
        /// it can (C = I + E·(I − S), S the simulation of that vision, E the usual error shift). Pieces still carry their
        /// shape tokens; this makes the beams and lamps themselves easier to tell apart.
        /// </summary>
        static Volume[] ColorVisionVolumes()
        {
            var sim = new[]
            {
                new[,] { { 0.567f, 0.433f, 0f }, { 0.558f, 0.442f, 0f }, { 0f, 0.242f, 0.758f } }, // protan
                new[,] { { 0.625f, 0.375f, 0f }, { 0.7f, 0.3f, 0f }, { 0f, 0.3f, 0.7f } },         // deutan
                new[,] { { 0.95f, 0.05f, 0f }, { 0f, 0.433f, 0.567f }, { 0f, 0.475f, 0.525f } },   // tritan
            };
            var shift = new[,] { { 0f, 0f, 0f }, { 0.7f, 1f, 0f }, { 0.7f, 0f, 1f } };
            string[] names = { "Protan", "Deutan", "Tritan" };
            var volumes = new Volume[3];
            for (int v = 0; v < 3; v++)
            {
                var c = new float[3, 3];
                for (int r = 0; r < 3; r++)
                    for (int col = 0; col < 3; col++)
                    {
                        float e = 0f;
                        for (int k = 0; k < 3; k++) e += shift[r, k] * ((k == col ? 1f : 0f) - sim[v][k, col]);
                        c[r, col] = (r == col ? 1f : 0f) + e;
                    }

                string path = $"{Root}/LumoColor{names[v]}.asset";
                AssetDatabase.DeleteAsset(path);
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var mixer = profile.Add<ChannelMixer>(true);
                mixer.redOutRedIn.Override(c[0, 0] * 100f);
                mixer.redOutGreenIn.Override(c[0, 1] * 100f);
                mixer.redOutBlueIn.Override(c[0, 2] * 100f);
                mixer.greenOutRedIn.Override(c[1, 0] * 100f);
                mixer.greenOutGreenIn.Override(c[1, 1] * 100f);
                mixer.greenOutBlueIn.Override(c[1, 2] * 100f);
                mixer.blueOutRedIn.Override(c[2, 0] * 100f);
                mixer.blueOutGreenIn.Override(c[2, 1] * 100f);
                mixer.blueOutBlueIn.Override(c[2, 2] * 100f);
                foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
                EditorUtility.SetDirty(profile);

                var volume = Node($"Color {names[v]}", null).AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 2f;
                volume.weight = 0f;
                volume.sharedProfile = profile;
                volumes[v] = volume;
            }
            return volumes;
        }

        /// <summary>Warm evening sky, sky-lit ambient and a light haze over the far islands, as in the reference art.</summary>
        static void Environment()
        {
            string path = $"{Root}/Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            sky.SetColor("_SkyTint", new Color(1f, 0.72f, 0.76f));
            sky.SetColor("_GroundColor", new Color(0.62f, 0.78f, 0.84f));
            sky.SetFloat("_Exposure", 1.35f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.95f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.98f, 0.84f, 0.80f);
            RenderSettings.fogStartDistance = 260f;
            RenderSettings.fogEndDistance = 900f;
            RenderSettings.sun = Object.FindAnyObjectByType<Light>();
        }

        // -------------------------------------------------------------------------------------------------- Bake

        /// <summary>Bakes lightmaps and light probes on the CPU at a small resolution, then occlusion culling.</summary>
        public static void Bake()
        {
            string path = $"{Root}/Lighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings { name = "Lumo Lighting" };
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
#pragma warning disable 618 // the CPU lightmapper is deprecated but is the one batch mode (-nographics) can run
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
#pragma warning restore 618
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapResolution = 3f;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 2;
            settings.directSampleCount = 16;
            settings.indirectSampleCount = 48;
            settings.environmentSampleCount = 48;
            settings.maxBounces = 1;
            settings.ao = true;
            settings.aoMaxDistance = 1.2f;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;

            Lightmapping.Bake();
            StaticOcclusionCulling.smallestOccluder = 2f;
            StaticOcclusionCulling.smallestHole = 0.3f;
            StaticOcclusionCulling.Compute();
        }
    }
}
