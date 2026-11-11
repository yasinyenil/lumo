using System.IO;
using Lumo.Game.Dev;
using Lumo.Game.Explore;
using Lumo.Game.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lumo.Editor
{
    /// <summary>
    /// Builds the v3 walking prototype scene (docs/v3/05 V3-1): a gray-box shore and village, Lumo with the lantern,
    /// a trail of three tracks that only show in the light, a mirror that sends light to a sign on an islet out of
    /// the lantern's reach, and the gate the sign opens. Rules come from Assets/Islands/graybox.json.
    /// Batch mode: Unity -batchmode -projectPath unity -executeMethod Lumo.Editor.ExploreGrayboxBuilder.CreateCli -quit
    /// </summary>
    public static class ExploreGrayboxBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Explore.unity";
        const string IslandPath = "Assets/Islands/graybox.json";

        static readonly Color Sand = new Color(0.86f, 0.78f, 0.62f);
        static readonly Color Grass = new Color(0.55f, 0.74f, 0.48f);
        static readonly Color Stone = new Color(0.52f, 0.5f, 0.48f);
        static readonly Color GateColor = new Color(0.62f, 0.42f, 0.86f);
        static readonly Color Sea = new Color(0.3f, 0.66f, 0.78f);

        [MenuItem("Lumo/Graybox/Create Explore Scene (v3)")]
        public static void Create() => Build();

        public static void CreateCli() => Build();

        static void Build()
        {
            // The scene first: opening it unloads unused assets, so assets loaded before it would be saved as null.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kit = WorldBuilder.Kit();
            AssetDatabase.ImportAsset(IslandPath, ImportAssetOptions.ForceSynchronousImport);
            var island = AssetDatabase.LoadAssetAtPath<TextAsset>(IslandPath);
            if (island == null)
            {
                Debug.LogError($"[Explore] Could not load {IslandPath}; the scene was not created.");
                return;
            }

            var world = new GameObject("World").transform;

            var sun = Node("Sun", world).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.78f, 0.8f, 0.95f);
            sun.intensity = 0.75f;
            sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.56f);

            // Ground: the shore (start), the village behind the wall, the islet with the sign, the sea under all.
            Box("Sea", world, new Vector3(4f, -0.9f, 6f), new Vector3(90f, 0.2f, 80f), kit, Sea, collider: false);
            Box("Shore", world, new Vector3(0f, -0.5f, 0f), new Vector3(28f, 1f, 20f), kit, Sand);
            Box("Village", world, new Vector3(0f, -0.5f, 18f), new Vector3(28f, 1f, 14f), kit, Grass);
            Box("Islet", world, new Vector3(22.5f, -0.5f, -4f), new Vector3(4f, 1f, 4f), kit, Sand);

            // The wall between shore and village with the gate in its gap.
            Box("Wall West", world, new Vector3(-8f, 1.5f, 10.5f), new Vector3(12f, 3f, 1f), kit, Stone);
            Box("Wall East", world, new Vector3(8f, 1.5f, 10.5f), new Vector3(12f, 3f, 1f), kit, Stone);
            Box("Gate", world, new Vector3(0f, 1.5f, 10.5f), new Vector3(4f, 3f, 0.8f), kit, GateColor).AddComponent<ZoneGate>().Setup("koy");

            // A few rocks to walk around and to block light.
            Box("Rock A", world, new Vector3(-3f, 0.6f, 3f), new Vector3(2.2f, 1.2f, 1.6f), kit, Stone);
            Box("Rock B", world, new Vector3(4f, 0.5f, -6f), new Vector3(1.6f, 1f, 2.4f), kit, Stone);
            Box("Hut", world, new Vector3(-6f, 1f, 20f), new Vector3(4f, 2f, 3f), kit, new Color(0.8f, 0.6f, 0.45f));

            // Invisible rails: there is no falling (docs/v3/01).
            Rail(world, new Vector3(0f, 1.5f, -10.25f), new Vector3(29f, 3f, 0.5f));
            Rail(world, new Vector3(0f, 1.5f, 25.25f), new Vector3(29f, 3f, 0.5f));
            Rail(world, new Vector3(-14.25f, 1.5f, 7.5f), new Vector3(0.5f, 3f, 36f));
            Rail(world, new Vector3(14.25f, 1.5f, 7.5f), new Vector3(0.5f, 3f, 36f));

            Zone(world, "kiyi", new Vector3(0f, 1f, 0f), new Vector3(28f, 2f, 19f));
            Zone(world, "koy", new Vector3(0f, 1f, 18.5f), new Vector3(28f, 2f, 13f));

            // The trail: three tracks towards the mirror, then the sign across the water.
            Track(world, kit, "gb-c1", new Vector3(-6f, 0.03f, -4f), 70f);
            Track(world, kit, "gb-c2", new Vector3(-1.5f, 0.03f, -2.5f), 75f);
            Track(world, kit, "gb-c3", new Vector3(3.5f, 0.03f, -3.5f), 95f);

            Box("Sign Post", world, new Vector3(23.2f, 1f, -4f), new Vector3(0.6f, 2f, 1.6f), kit, Stone);
            var sign = Quad("Sign gb-c4", world, new Vector3(21.6f, 0.03f, -4f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.6f, 1.6f, 1f), kit.beam);
            sign.gameObject.AddComponent<ClueView>().Setup("gb-c4", sign);

            var mirror = Node("Mirror", world);
            mirror.transform.position = new Vector3(9f, 0f, -4f);
            var mirrorCollider = mirror.AddComponent<CapsuleCollider>();
            mirrorCollider.radius = 0.3f;
            mirrorCollider.height = 1.6f;
            mirrorCollider.center = new Vector3(0f, 0.8f, 0f);
            Box("Stand", mirror.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.3f, 0.7f), kit, Stone, collider: false);
            Box("Glass", mirror.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 1.3f, 0.12f), kit, new Color(0.75f, 0.92f, 1f), collider: false);
            Box("Pointer", mirror.transform, new Vector3(0f, 0.2f, 0.55f), new Vector3(0.18f, 0.12f, 0.6f), kit, new Color(1f, 0.8f, 0.3f), collider: false);
            // An opaque glowing beam: an additive one washes out over bright sand.
            var beamGlow = kit.Colored(kit.glow, new Color(1f, 0.86f, 0.4f));
            var line = Node("Beam", mirror.transform).AddComponent<LineRenderer>();
            line.sharedMaterial = beamGlow;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = 0.22f;
            line.numCapVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            // Where the beam lands: a glowing disc on the ground under its tip.
            var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mark.name = "Beam End";
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.transform.SetParent(world, false);
            mark.transform.localScale = new Vector3(1.3f, 0.04f, 1.3f);
            mark.GetComponent<MeshRenderer>().sharedMaterial = beamGlow;
            mark.SetActive(false);
            mirror.AddComponent<WorldMirror>().Setup(line, mark.transform);

            // Ingredients, the workshop table and the islander who wants tea (docs/v3/01 "Atölye").
            var weed = new Color(0.3f, 0.6f, 0.4f);
            Box("Seaweed 1", world, new Vector3(-11f, 0.3f, 4f), new Vector3(0.5f, 0.6f, 0.5f), kit, weed, collider: false).AddComponent<ItemView>().Setup("gb-yosun-1");
            Box("Seaweed 2", world, new Vector3(11f, 0.3f, 6f), new Vector3(0.5f, 0.6f, 0.5f), kit, weed, collider: false).AddComponent<ItemView>().Setup("gb-yosun-2");
            Box("Shell", world, new Vector3(0f, 0.25f, -8f), new Vector3(0.5f, 0.3f, 0.5f), kit, new Color(0.97f, 0.85f, 0.78f), collider: false).AddComponent<ItemView>().Setup("gb-kabuk");
            Box("Hot Spring", world, new Vector3(9f, 0.25f, 21f), new Vector3(1.6f, 0.5f, 1.6f), kit, new Color(0.45f, 0.75f, 0.95f)).AddComponent<ItemView>().Setup("gb-su");
            Box("Workshop Table", world, new Vector3(2f, 0.5f, 17f), new Vector3(2.4f, 1f, 1.2f), kit, new Color(0.66f, 0.45f, 0.3f)).AddComponent<CraftTable>();
            Box("Nine Tula", world, new Vector3(-3f, 0.9f, 18.5f), new Vector3(0.9f, 1.8f, 0.9f), kit, new Color(0.9f, 0.4f, 0.4f)).AddComponent<QuestGiver>().Setup("QST_GB_01");

            // Camera.
            var camGo = Node("Main Camera", null);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.3f);
            cam.fieldOfView = 35f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.renderShadows = false;
            camGo.AddComponent<CinemachineBrain>();
            camGo.AddComponent<AudioListener>();
            var vcam = Node("Follow Camera", null).AddComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.FieldOfView = 35f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 300f;
            vcam.Lens = lens;

            // Lumo.
            var input = Node("Input", null).AddComponent<ExploreInput>();
            var lumo = Node("Lumo", null);
            lumo.transform.position = new Vector3(-10f, 0.05f, -6f);
            var cc = lumo.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.6f, 0f);
            cc.stepOffset = 0.25f;
            var body = Node("Body", lumo.transform);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Glow";
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(body.transform, false);
            ball.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            ball.transform.localScale = Vector3.one * 0.9f;
            ball.GetComponent<MeshRenderer>().sharedMaterial = kit.Colored(kit.glow, new Color(1f, 0.85f, 0.35f));
            Box("Nose", body.transform, new Vector3(0f, 0.55f, 0.45f), new Vector3(0.2f, 0.2f, 0.3f), kit, new Color(0.2f, 0.15f, 0.25f), collider: false);

            var motor = lumo.AddComponent<PlayerMotor>();
            motor.Setup(input, camGo.transform, body.transform);

            var spot = Node("Lantern Light", lumo.transform).AddComponent<Light>();
            spot.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            spot.type = LightType.Spot;
            spot.range = 10f;
            spot.spotAngle = 62f;
            spot.innerSpotAngle = 40f;
            spot.intensity = 8f;
            spot.color = new Color(1f, 0.9f, 0.65f);
            spot.shadows = LightShadows.None;
            var cone = Node("Lantern Cone", lumo.transform);
            cone.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var coneFilter = cone.AddComponent<MeshFilter>();
            var coneRenderer = cone.AddComponent<MeshRenderer>();
            coneRenderer.sharedMaterial = kit.beam;
            coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lantern = lumo.AddComponent<Lantern>();
            lantern.Setup(input, motor, camGo.transform, spot, coneFilter);
            var interactor = lumo.AddComponent<PlayerInteractor>();
            interactor.Setup(input);

            vcam.gameObject.AddComponent<FollowCamera>().Setup(vcam, motor);

            var director = Node("Director", null).AddComponent<ExploreDirector>();
            director.Setup(island, input);
            Node("Dev HUD", null).AddComponent<ExploreHud>().Setup(input, director, lantern, motor, interactor);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Explore] {ScenePath} created. Press Play: WASD, Space = light, E = use, H = help.");
        }

        static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, WorldKit kit, Color color, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = kit.Colored(kit.tint, color);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Rail(Transform parent, Vector3 pos, Vector3 size)
        {
            var go = Node("Rail", parent);
            go.transform.localPosition = pos;
            go.AddComponent<BoxCollider>().size = size;
            // Rails stop Lumo, not light.
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
        }

        static void Zone(Transform parent, string id, Vector3 pos, Vector3 size)
        {
            var go = Node("Zone " + id, parent);
            go.transform.localPosition = pos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            go.AddComponent<ZoneTrigger>().Setup(id);
        }

        static void Track(Transform parent, WorldKit kit, string id, Vector3 pos, float yaw)
        {
            var quad = Quad("Track " + id, parent, pos, Quaternion.Euler(90f, yaw, 0f), new Vector3(0.9f, 1.5f, 1f), kit.beam);
            quad.gameObject.AddComponent<ClueView>().Setup(id, quad);
        }

        static MeshRenderer Quad(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }
    }
}
