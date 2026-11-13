using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumo.Game.Explore;
using Lumo.Game.World;
using Lumo.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Lumo.Editor
{
    /// <summary>
    /// Builds the gray box of island 1, Kırmızı Mercan (docs/v3/05 V3-1 paket F): the pier, the village and the rocks.
    /// Pier: a trail of three tracks that only show in the light, a mirror that sends light to a sign on an islet out
    /// of the lantern's reach, and the village gate the sign opens. Village: Nine Tüla, who wants Coral Tea, the
    /// workshop table, and the Lantern Room whose lamp opens the way to the rocks. Rocks: the hot spring, Pinch stuck
    /// in a rock (a second mirror wakes the glow-flower that frees him) and an extra Lantern Room. The ground is
    /// still boxes, but everything Lumo uses is a low-poly piece that reads as what it is, and the HUD is the real
    /// one (Lumo.UI.ExploreScreen). Rules come from Assets/Islands/01.json.
    /// Batch mode: Unity -batchmode -projectPath unity -executeMethod Lumo.Editor.ExploreGrayboxBuilder.CreateCli -quit
    /// </summary>
    public static class ExploreGrayboxBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Explore.unity";
        const string IslandPath = "Assets/Islands/01.json";
        // Its own folder: building the game scene wipes World/Generated.
        const string MeshFolder = "Assets/_Project/World/Explore";

        static readonly Color Sand = new Color(0.86f, 0.78f, 0.62f);
        static readonly Color Grass = new Color(0.55f, 0.74f, 0.48f);
        static readonly Color Stone = new Color(0.52f, 0.5f, 0.48f);
        static readonly Color Sea = new Color(0.3f, 0.66f, 0.78f);

        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        [MenuItem("Lumo/Graybox/Create Explore Scene (v3)")]
        public static void Create() => Build();

        public static void CreateCli() => Build();

        static void Build()
        {
            // The scene first: opening it unloads unused assets, so assets loaded before it would be saved as null.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kit = WorldBuilder.Kit();
            Meshes.Clear();
            Directory.CreateDirectory(MeshFolder);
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
            Box("Threshold", world, new Vector3(0f, -0.52f, 10.5f), new Vector3(28f, 1f, 1.2f), kit, Stone);
            Box("Village", world, new Vector3(0f, -0.5f, 18f), new Vector3(28f, 1f, 14f), kit, Grass);
            Box("Islet", world, new Vector3(22.5f, -0.5f, -4f), new Vector3(4f, 1f, 4f), kit, Sand);
            Box("Rocks", world, new Vector3(24.25f, -0.5f, 18f), new Vector3(20.5f, 1f, 14f), kit, new Color(0.74f, 0.68f, 0.6f));
            Box("Ledge", world, new Vector3(44f, -0.5f, 18f), new Vector3(4f, 1f, 4f), kit, new Color(0.74f, 0.68f, 0.6f));

            // The wall between shore and village with the gate in its gap.
            Solid(Model("Wall West", world, Saved("WallWest", ExploreProps.Wall(12f, 1)), kit.atlas, new Vector3(-8f, 0f, 10.5f)), new Vector3(12f, 3f, 1f));
            Solid(Model("Wall East", world, Saved("WallEast", ExploreProps.Wall(12f, 2)), kit.atlas, new Vector3(8f, 0f, 10.5f)), new Vector3(12f, 3f, 1f));
            var gate = Model("Gate", world, Saved("Gate", ExploreProps.GateDoor()), kit.atlas, new Vector3(0f, 0f, 10.5f));
            Solid(gate, new Vector3(4f, 3f, 0.8f));
            gate.AddComponent<ZoneGate>().Setup("koy");

            // The wall between village and rocks, running north-south, with the gate the Lantern Room opens.
            Solid(Model("Wall Rocks South", world, Saved("WallRocksSouth", ExploreProps.Wall(5f, 3)), kit.atlas, new Vector3(14f, 0f, 13.5f), 90f), new Vector3(5f, 3f, 1f));
            Solid(Model("Wall Rocks North", world, Saved("WallRocksNorth", ExploreProps.Wall(5f, 4)), kit.atlas, new Vector3(14f, 0f, 22.5f), 90f), new Vector3(5f, 3f, 1f));
            var rocksGate = Model("Rocks Gate", world, Saved("Gate", ExploreProps.GateDoor()), kit.atlas, new Vector3(14f, 0f, 18f), 90f);
            Solid(rocksGate, new Vector3(4f, 3f, 0.8f));
            rocksGate.AddComponent<ZoneGate>().Setup("kayalik");

            // Rocks to walk around and to block light; a hut; things that make it a shore.
            Solid(Model("Rock A", world, Saved("RockA", Props.Rock(3, 1.5f, Pal.Rock, Pal.Moss)), kit.atlas, new Vector3(-3f, 0f, 3f)), new Vector3(2.2f, 1.6f, 2f));
            Solid(Model("Rock B", world, Saved("RockB", Props.Rock(8, 1.3f, Pal.Rock, Pal.Moss)), kit.atlas, new Vector3(4f, 0f, -6f)), new Vector3(1.9f, 1.4f, 1.8f));
            Solid(Model("Hut", world, Saved("Hut", ExploreProps.Hut()), kit.atlas, new Vector3(-6f, 0f, 21f)), new Vector3(3.4f, 1.8f, 2.6f));
            var palm = Saved("Palm", Props.Palm(1));
            Model("Palm 1", world, palm, kit.atlas, new Vector3(-12.5f, 0f, -8f), 20f, 1.2f);
            Model("Palm 2", world, palm, kit.atlas, new Vector3(12.5f, 0f, -1f), 200f, 1.1f);
            Model("Palm 3", world, palm, kit.atlas, new Vector3(-12.5f, 0f, 8f), 110f, 1.3f);
            Model("Coral 1", world, Saved("Coral1", Props.Coral(1, Pal.CoralRed)), kit.atlas, new Vector3(7f, 0f, -8.5f), 0f, 1.6f);
            Model("Coral 2", world, Saved("Coral2", Props.Coral(2, Pal.CoralPink)), kit.atlas, new Vector3(-8.5f, 0f, 1f), 40f, 1.4f);
            Model("Crab", world, Saved("Crab", Props.Crab()), kit.atlas, new Vector3(6f, 0f, 5f), 30f, 1f);
            var flowerA = Saved("FlowerA", Props.Flower(0, Pal.FlowerPink));
            var flowerB = Saved("FlowerB", Props.Flower(1, Pal.FlowerYellow));
            var flowerSpots = new[] { new Vector3(-10f, 0f, 14f), new Vector3(-1f, 0f, 22f), new Vector3(6f, 0f, 14.5f), new Vector3(11f, 0f, 17f), new Vector3(-9f, 0f, 23f), new Vector3(4f, 0f, 23.5f) };
            for (int i = 0; i < flowerSpots.Length; i++)
                Model("Flower", world, i % 2 == 0 ? flowerA : flowerB, kit.atlas, flowerSpots[i], i * 50f, 2.2f);

            // Invisible rails: there is no falling (docs/v3/01).
            Rail(world, new Vector3(0f, 1.5f, -10.25f), new Vector3(29f, 3f, 0.5f));
            Rail(world, new Vector3(10f, 1.5f, 25.25f), new Vector3(49.5f, 3f, 0.5f));
            Rail(world, new Vector3(-14.25f, 1.5f, 7.5f), new Vector3(0.5f, 3f, 36f));
            Rail(world, new Vector3(14.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 21.5f));
            Rail(world, new Vector3(24.5f, 1.5f, 10.75f), new Vector3(21f, 3f, 0.5f));
            Rail(world, new Vector3(34.75f, 1.5f, 18f), new Vector3(0.5f, 3f, 15f));

            Zone(world, "iskele", new Vector3(0f, 1f, 0f), new Vector3(28f, 2f, 19f));
            Zone(world, "koy", new Vector3(0f, 1f, 18.5f), new Vector3(27f, 2f, 13f));
            Zone(world, "kayalik", new Vector3(24.5f, 1f, 18f), new Vector3(19f, 2f, 13f));

            // The trail: three pairs of paw prints towards the mirror, then the sign across the water, whose glowing
            // arrow points back at the gate it opens.
            var prints = Saved("Footprints", ExploreProps.Footprints());
            Clue(world, kit, "01-c1", prints, new Vector3(-6f, 0.03f, -4f), 70f, 1.5f);
            Clue(world, kit, "01-c2", prints, new Vector3(-1.5f, 0.03f, -2.5f), 75f, 1.5f);
            Clue(world, kit, "01-c3", prints, new Vector3(3.5f, 0.03f, -3.5f), 95f, 1.5f);
            Model("Sign Post", world, Saved("SignPost", ExploreProps.SignPost()), kit.atlas, new Vector3(23.5f, 0f, -3.2f), 15f, 1.3f);
            Clue(world, kit, "01-c4", Saved("ArrowMark", ExploreProps.Arrow(Pal.White)), new Vector3(21.8f, 0.03f, -4.2f), -56f, 2.2f);

            Mirror(world, kit, "Mirror", new Vector3(9f, 0f, -4f));

            // The rocks: Pinch is stuck; the glow-flower that frees him is across the water, out of the lantern's reach.
            Mirror(world, kit, "Rocks Mirror", new Vector3(31f, 0f, 18f));
            Model("Ledge Coral", world, Saved("Coral1", Props.Coral(1, Pal.CoralRed)), kit.atlas, new Vector3(45.2f, 0f, 19f), 0f, 1.8f);
            Clue(world, kit, "01-k1", Saved("GlowFlower", ExploreProps.GlowFlower()), new Vector3(43.2f, 0.03f, 18f), 0f, 2.2f);
            var pinch = Model("Pinch", world, Saved("Crab", Props.Crab()), kit.atlas, new Vector3(19f, 0f, 14f), 160f, 1.7f);
            var pinchCollider = pinch.AddComponent<CapsuleCollider>();
            pinchCollider.radius = 0.4f;
            pinchCollider.height = 0.8f;
            pinchCollider.center = new Vector3(0f, 0.4f, 0f);
            pinch.AddComponent<QuestGiver>().Setup("QST_01_01");
            Solid(Model("Pinch Rock", world, Saved("RockB", Props.Rock(8, 1.3f, Pal.Rock, Pal.Moss)), kit.atlas, new Vector3(20.3f, 0f, 14.4f), 40f), new Vector3(1.6f, 1.2f, 1.6f));
            Solid(Model("Rocks Boulder", world, Saved("RockA", Props.Rock(3, 1.5f, Pal.Rock, Pal.Moss)), kit.atlas, new Vector3(25f, 0f, 22.5f), 70f, 1.2f), new Vector3(2.4f, 1.8f, 2.2f));

            // Ingredients, the workshop table and the islander who wants tea (docs/v3/01 "Atölye").
            var weed = Saved("Seaweed", ExploreProps.Seaweed(4));
            Model("Seaweed 1", world, weed, kit.atlas, new Vector3(-11f, 0f, 4f), 0f, 1.4f).AddComponent<ItemView>().Setup("01-yosun-1");
            Model("Seaweed 2", world, weed, kit.atlas, new Vector3(11f, 0f, 6f), 130f, 1.4f).AddComponent<ItemView>().Setup("01-yosun-2");
            Model("Shell", world, Saved("Shell", Props.Shell(0)), kit.atlas, new Vector3(0f, 0.05f, -8f), 180f, 2.6f).AddComponent<ItemView>().Setup("01-kabuk", true, 1f);
            var spring = Model("Hot Spring", world, Saved("HotSpring", ExploreProps.HotSpring()), kit.atlas, new Vector3(21f, 0f, 22f), 0f, 1.2f);
            Solid(spring, new Vector3(1.7f, 0.4f, 1.7f));
            spring.AddComponent<ItemView>().Setup("01-su", false, 2.1f);
            var table = Model("Workshop Table", world, Saved("WorkTable", ExploreProps.WorkTable()), kit.atlas, new Vector3(2f, 0f, 17f));
            Solid(table, new Vector3(2.3f, 0.95f, 1.1f));
            table.AddComponent<CraftTable>();
            var granny = Model("Nine Tula", world, Saved("Granny", ExploreProps.Granny()), kit.atlas, new Vector3(-3f, 0f, 18.5f), 0f, 1.25f);
            var grannyCollider = granny.AddComponent<CapsuleCollider>();
            grannyCollider.radius = 0.45f;
            grannyCollider.height = 1.5f;
            grannyCollider.center = new Vector3(0f, 0.75f, 0f);
            granny.AddComponent<QuestGiver>().Setup("QST_01_02");

            // Lantern Rooms (docs/v3/01): the one in the village opens the way to the rocks; the one there is extra.
            var door = Saved("RoomDoor", ExploreProps.RoomDoor());
            var doorLamp = Saved("RoomDoorLamp", ExploreProps.RoomDoorLamp());
            Portal(world, kit, "01-oda-1", door, doorLamp, new Vector3(10.5f, 0f, 13.5f));
            Portal(world, kit, "01-oda-2", door, doorLamp, new Vector3(30f, 0f, 23f));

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

            // Lumo: the round yellow spirit from the character sheet, with the lantern in hand.
            var input = Node("Input", null).AddComponent<ExploreInput>();
            var lumo = Node("Lumo", null);
            lumo.transform.position = new Vector3(-10f, 0.05f, -6f);
            var cc = lumo.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.6f, 0f);
            cc.stepOffset = 0.25f;
            var body = Node("Body", lumo.transform);
            // The character meshes face -z; the motor turns Body so that +z is where Lumo goes.
            var turned = Node("Model", body.transform);
            turned.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Model("Glow", turned.transform, Saved("LumoBody", Props.LumoBody()), kit.Colored(kit.glow, new Color(1f, 0.82f, 0.3f)), Vector3.zero, 0f, 1.5f);
            Model("Face", turned.transform, Saved("LumoFace", Props.LumoFace()), kit.atlas, Vector3.zero, 0f, 1.5f);
            Model("Lantern", body.transform, Saved("LanternCage", ExploreProps.LanternCage()), kit.atlas, new Vector3(0.62f, 0.4f, 0.2f), 0f, 1.6f);
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.transform.SetParent(body.transform, false);
            flame.transform.localPosition = new Vector3(0.62f, 0.57f, 0.2f);
            flame.transform.localScale = Vector3.one * 0.18f;
            flame.GetComponent<MeshRenderer>().sharedMaterial = kit.Colored(kit.glow, new Color(1f, 0.95f, 0.7f));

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

            // Tap-to-walk: where Lumo is going is marked with a ring on the ground.
            var goal = Model("Walk Goal", world, Saved("WalkGoal", Props.MarkRing()), kit.Colored(kit.glow, new Color(1f, 0.9f, 0.55f)), Vector3.zero, 0f, 1.4f);
            lumo.AddComponent<TapWalker>().Setup(input, cam, goal.transform);

            vcam.gameObject.AddComponent<FollowCamera>().Setup(vcam, motor);

            var director = Node("Director", null).AddComponent<ExploreDirector>();
            director.Setup(island, input);
            director.gameObject.AddComponent<ExploreNav>().Setup(director);

            // Where a Lantern Room is played: a platform out at sea with the game's own puzzle board on it.
            var stage = Node("Room Stage", null);
            stage.transform.position = new Vector3(0f, 0f, -90f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Floor";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(stage.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            floor.transform.localScale = new Vector3(18f, 0.15f, 18f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = kit.Colored(kit.tint, Sand);
            var anchor = Node("Board", stage.transform);
            var puzzle = stage.AddComponent<PuzzleManager>();
            puzzle.SetupStage(kit, anchor.transform, cam);
            var roomCam = Node("Room Camera", stage.transform).AddComponent<CinemachineCamera>();
            roomCam.Lens = lens;
            roomCam.Priority = 20;
            var roomIsland = Lumo.Core.Explore.IslandJson.Parse(island.text);
            var roomLevels = roomIsland.Rooms
                .Select(r => AssetDatabase.FindAssets(r.Level, new[] { "Assets/Levels" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileName(p) == r.Level + ".json"))
                .Where(p => p != null)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();
            if (roomLevels.Length != roomIsland.Rooms.Count)
                Debug.LogError($"[Explore] {roomIsland.Rooms.Count} rooms but {roomLevels.Length} level files were found.");
            var rooms = stage.AddComponent<RoomStage>();
            rooms.Setup(director, input, puzzle, roomCam, roomLevels);

            // The HUD: the game's panel settings and style sheet, every string table.
            var panel = GameSceneBuilder.PanelSettingsAsset();
            var tables = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Localization/Tables" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".txt"))
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(GameSceneBuilder.StylePath);
            if (panel == null || sheet == null || tables.Length == 0)
                Debug.LogError($"[Explore] HUD assets are missing (panel {panel != null}, style sheet {sheet != null}, {tables.Length} string tables).");
            var hud = Node("HUD", null);
            hud.AddComponent<UIDocument>().panelSettings = panel;
            var screen = hud.AddComponent<ExploreScreen>();
            screen.Setup(tables, sheet, input, director, lantern, interactor, cam);
            screen.SetupRooms(rooms);

            AssetDatabase.SaveAssets();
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

        /// <summary>Saves a generated mesh as an asset, so the scene and builds keep it; one asset per key.</summary>
        static Mesh Saved(string key, Mesh mesh)
        {
            if (Meshes.TryGetValue(key, out var saved) && saved != null) return saved;
            AssetDatabase.CreateAsset(mesh, $"{MeshFolder}/{key}.asset");
            Meshes[key] = mesh;
            return mesh;
        }

        static GameObject Model(string name, Transform parent, Mesh mesh, Material material, Vector3 pos, float yaw = 0f, float scale = 1f)
        {
            var go = Node(name, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A box collider of <paramref name="size"/> (world units) standing on the model's origin.</summary>
        static GameObject Solid(GameObject go, Vector3 size)
        {
            float s = go.transform.localScale.x;
            var box = go.AddComponent<BoxCollider>();
            box.size = size / s;
            box.center = new Vector3(0f, size.y / 2f / s, 0f);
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

        /// <summary>
        /// A mirror standing in the world: light on it leaves as a beam the way its arrow points, the context button
        /// turns it. The beam is an opaque glowing line (an additive one washes out over bright sand) and a glowing
        /// disc marks where it lands.
        /// </summary>
        static void Mirror(Transform world, WorldKit kit, string name, Vector3 pos)
        {
            var mirror = Node(name, world);
            mirror.transform.position = pos;
            var collider = mirror.AddComponent<CapsuleCollider>();
            collider.radius = 0.4f;
            collider.height = 2.2f;
            collider.center = new Vector3(0f, 1.1f, 0f);
            Model("Frame", mirror.transform, Saved("MirrorFrame", Props.MirrorFrame(true)), kit.atlas, Vector3.zero, 0f, 2.2f);
            Model("Glass", mirror.transform, Saved("MirrorGlass", Props.MirrorGlass()), kit.Colored(kit.glow, new Color(0.62f, 0.8f, 0.9f)), Vector3.zero, 0f, 2.2f);
            Model("Pointer", mirror.transform, Saved("ArrowGold", ExploreProps.Arrow(Pal.Gold)), kit.atlas, new Vector3(0f, 0.05f, 1.1f), 0f, 0.9f);
            var glow = kit.Colored(kit.glow, new Color(1f, 0.86f, 0.4f));
            var line = Node("Beam", mirror.transform).AddComponent<LineRenderer>();
            line.sharedMaterial = glow;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = 0.22f;
            line.numCapVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.enabled = false;
            var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mark.name = name + " Beam End";
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.transform.SetParent(world, false);
            mark.transform.localScale = new Vector3(1.3f, 0.04f, 1.3f);
            mark.GetComponent<MeshRenderer>().sharedMaterial = glow;
            mark.SetActive(false);
            mirror.AddComponent<WorldMirror>().Setup(line, mark.transform);
        }

        /// <summary>The door of a Lantern Room: an arch with a lamp that lights once the room is solved.</summary>
        static void Portal(Transform parent, WorldKit kit, string room, Mesh door, Mesh lampMesh, Vector3 pos)
        {
            var go = Model("Room " + room, parent, door, kit.atlas, pos);
            Solid(go, new Vector3(2.6f, 3f, 0.8f));
            var lamp = Model("Lamp", go.transform, lampMesh, kit.Colored(kit.glow, new Color(1f, 0.85f, 0.4f)), Vector3.zero);
            lamp.SetActive(false);
            go.AddComponent<RoomPortal>().Setup(room, lamp);
        }

        /// <summary>A clue drawn on the ground in light: hidden until its turn, it shimmers under the lantern (ClueView).</summary>
        static void Clue(Transform parent, WorldKit kit, string id, Mesh mesh, Vector3 pos, float yaw, float scale)
        {
            var go = Model("Clue " + id, parent, mesh, kit.beam, pos, yaw, scale);
            go.AddComponent<ClueView>().Setup(id, go.GetComponent<MeshRenderer>());
        }
    }
}
