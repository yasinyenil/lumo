using System;
using System.Collections.Generic;
using Lumo.Core;
using Lumo.Core.Explore;
using Lumo.Game.World;
using Unity.Cinemachine;
using UnityEngine;
using PlayMode = Lumo.Core.PlayMode;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Where a Lantern Room is played (docs/v3/04 "RoomPortal"): going through a door hands over to the game's own
    /// puzzle (<see cref="PuzzleManager"/>, unchanged rules and board), set on a platform apart from the island,
    /// and the camera glides there. Leaving hands back to walking; a solved puzzle is reported to the island's
    /// rules on the way out. The HUD decides when to leave and feeds the board its taps.
    /// </summary>
    public sealed class RoomStage : MonoBehaviour
    {
        [SerializeField] ExploreDirector director;
        [SerializeField] ExploreInput input;
        [SerializeField] PuzzleManager puzzle;
        [SerializeField] CinemachineCamera roomCamera;
        [SerializeField] TextAsset[] levels = new TextAsset[0];
        [SerializeField] float pitch = 62f;
        [Tooltip("Room left around the board for the HUD, in meters.")]
        [SerializeField] float margin = 1.6f;

        readonly Dictionary<string, LevelData> _levels = new Dictionary<string, LevelData>();

        public PuzzleManager Puzzle => puzzle;
        /// <summary>The room being played, or null while walking.</summary>
        public RoomData Room { get; private set; }
        public LevelData Level { get; private set; }
        public bool Active => Room != null;

        public event Action Entered;
        public event Action Left;

        public void Setup(ExploreDirector exploreDirector, ExploreInput exploreInput, PuzzleManager manager, CinemachineCamera camera, TextAsset[] levelFiles)
        {
            director = exploreDirector;
            input = exploreInput;
            puzzle = manager;
            roomCamera = camera;
            levels = levelFiles;
        }

        void Awake()
        {
            foreach (var asset in levels)
            {
                if (asset == null) continue;
                try
                {
                    var level = LevelJson.Parse(asset.text);
                    _levels[level.Id] = level;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Explore] Level {asset.name} could not be read: {e.Message}", asset);
                }
            }
            if (roomCamera != null) roomCamera.gameObject.SetActive(false);
        }

        void Start()
        {
            if (director == null) return;
            director.RoomEntered += Enter;
            foreach (var room in director.Island.Rooms)
                if (!_levels.ContainsKey(room.Level)) Debug.LogError($"[Explore] Room {room.Id}: level {room.Level} is not assigned to the stage.");
        }

        void OnDestroy()
        {
            if (director != null) director.RoomEntered -= Enter;
        }

        void Enter(RoomData room)
        {
            if (Active || puzzle == null || !_levels.TryGetValue(room.Level, out var level)) return;
            Room = room;
            Level = level;
            // Story mode: no move limit that matters, every hint tier, nothing spent. The player's own profile comes
            // with the save (docs/v3/05 paket L).
            puzzle.Begin(level, new ProfileData { Mode = PlayMode.Explore }, 0);
            if (input != null) input.Blocked = true;
            Frame(snap: true);
            if (roomCamera != null) roomCamera.gameObject.SetActive(true);
            Entered?.Invoke();
        }

        /// <summary>Back to the island. A solved puzzle lights the room's lamp there.</summary>
        public void Leave()
        {
            if (!Active) return;
            var room = Room;
            bool solved = puzzle.Session != null && puzzle.Session.Solved;
            Room = null;
            Level = null;
            puzzle.End();
            if (roomCamera != null) roomCamera.gameObject.SetActive(false);
            if (input != null) input.Blocked = false;
            Left?.Invoke();
            if (solved && director != null) director.Report(WorldEvent.Room(room.Id));
        }

        void LateUpdate()
        {
            // Every frame: the screen may turn or resize.
            if (Active) Frame(snap: false);
        }

        /// <summary>Puts the room camera over the board so all of it shows, with room for the HUD.</summary>
        void Frame(bool snap)
        {
            if (roomCamera == null) return;
            var bounds = puzzle.BoardBounds;
            var rot = Quaternion.Euler(pitch, 0f, 0f);
            float tanV = Mathf.Tan(roomCamera.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height);
            float halfW = bounds.extents.x + margin;
            float halfD = bounds.extents.z * Mathf.Sin(pitch * Mathf.Deg2Rad) + margin;
            float distance = Mathf.Max(halfW / tanH, halfD / tanV);
            var at = bounds.center - rot * Vector3.forward * distance;
            roomCamera.transform.SetPositionAndRotation(snap ? at : Vector3.Lerp(roomCamera.transform.position, at, 8f * Time.unscaledDeltaTime), rot);
        }
    }
}
