using System;
using Lumo.Core;
using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// Runs the puzzle on an island: one LevelSession (rules, clock, hints, results in Lumo.Core / Lumo.Game.Flow),
    /// its 3D board (PuzzleView) and the player's fingers. Taps turn pieces; a drag turns a mirror, pushes ice the
    /// way of the drag or carries a glass to the cell where the finger lifts; tapping still works for every piece
    /// ("seç + hedef hücreye dokun", docs/08). The UI decides when input reaches it and shows the result.
    /// </summary>
    public sealed class PuzzleManager : MonoBehaviour
    {
        [SerializeField] WorldDirector world;
        [SerializeField] Camera cam;
        [Tooltip("Without a WorldDirector (a Lantern Room in the walking world): the kit and where the board stands.")]
        [SerializeField] WorldKit stageKit;
        [SerializeField] Transform stageAnchor;

        PuzzleView _view;
        Vector2 _pressAt;
        int _pressPiece = -1;
        bool _pressed;
        float _pulseTime;
        int _hintPiece = -1;
        readonly RaycastHit[] _hits = new RaycastHit[16];

        public LevelSession Session { get; private set; }

        /// <summary>Piece the hint points at, or -1; setting it redraws the mark.</summary>
        public int HintPiece
        {
            get => _hintPiece;
            set
            {
                if (_hintPiece == value) return;
                _hintPiece = value;
                if (Session != null) _view?.Refresh(_hintPiece, Selected, 1f);
            }
        }
        public int Selected { get; private set; } = -1;

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set
            {
                _reducedMotion = value;
                if (_view != null) _view.ReducedMotion = value;
            }
        }

        bool _reducedMotion;

        /// <summary>The source the Light button dims: the last dimmable source touched, else the first.</summary>
        public int DimTarget { get; private set; } = -1;

        /// <summary>A move went through (or undo/reset); the HUD refreshes.</summary>
        public event Action Changed;

        /// <summary>A tutorial-style notice for the speech bubble: a loc key.</summary>
        public event Action<string> Notice;

        /// <summary>A move went through (turn, place, slide, wait, dim): sound and haptics react.</summary>
        public event Action<Move> Moved;

        /// <summary>The last move was taken back.</summary>
        public event Action Undone;

        /// <summary>Light reached a target and satisfied it (after the beam's growth): piece index and color.</summary>
        public event Action<int, LightColor> Lit;

        /// <summary>The solved board's celebration started (just before the result card).</summary>
        public event Action Celebrated;

        /// <summary>The beam reached the level's spark.</summary>
        public event Action SparkLit;

        public bool Active => Session != null;

        public void Setup(WorldDirector worldDirector, Camera camera)
        {
            world = worldDirector;
            cam = camera;
        }

        /// <summary>For a board on a stage of its own, outside the archipelago scene (docs/v3/04 "RoomPortal").</summary>
        public void SetupStage(WorldKit kit, Transform anchor, Camera camera)
        {
            world = null;
            stageKit = kit;
            stageAnchor = anchor;
            cam = camera;
        }

        public Bounds BoardBounds => _view?.WorldBounds() ?? new Bounds();

        public void Begin(LevelData level, ProfileData profile, int autoHintSeconds)
        {
            End();
            Session = new LevelSession(level, profile, autoHintSeconds);
            _hintPiece = Selected = DimTarget = -1;
            for (int i = 0; i < level.Pieces.Count; i++)
                if (level.Pieces[i].CanDim) { DimTarget = i; break; }
            if (_view == null)
            {
                _view = new PuzzleView(world != null ? world.Kit : stageKit, transform) { ReducedMotion = _reducedMotion };
                _view.Lit += (piece, color) => Lit?.Invoke(piece, color);
                _view.Celebrated += () => Celebrated?.Invoke();
                _view.SparkLit += () => SparkLit?.Invoke();
            }
            _view.Costume = Wardrobe.Worn(profile);
            var anchor = stageAnchor;
            if (world != null)
            {
                var island = world.Island(level.Island);
                anchor = island != null ? island.PuzzleAnchor : world.transform;
            }
            _view.Show(Session.Board, anchor);
            _view.Refresh(-1, -1, 0f, animate: false);
        }

        public void End()
        {
            _view?.Clear();
            Session = null;
            _pressed = false;
        }

        /// <param name="fromHint">The tier-3 hint plays it for the player (LevelSession.TryMove).</param>
        public bool TryMove(Move move, bool fromHint = false)
        {
            if (Session == null || !Session.TryMove(move, fromHint)) return false;
            if (move.PieceIndex >= 0) Nudge(move.PieceIndex);
            AfterChange();
            Moved?.Invoke(move);
            return true;
        }

        public void Undo()
        {
            if (Session == null || !Session.Undo()) return;
            AfterChange();
            Undone?.Invoke();
        }

        public void Reset()
        {
            if (Session == null) return;
            Session.Reset();
            AfterChange();
        }

        /// <summary>Shows a hint: the piece glows, and with <paramref name="ghost"/> its right turn or place appears too.</summary>
        public void ShowHint(Move move, bool ghost)
        {
            if (Session == null) return;
            HintPiece = move.PieceIndex;
            if (ghost && move.PieceIndex >= 0) _view?.ShowGhost(move.PieceIndex, Session.Board.StatesAfter(move));
        }

        public void Dim()
        {
            if (DimTarget >= 0) TryMove(Move.Dim(DimTarget));
        }

        void AfterChange()
        {
            _hintPiece = -1;
            Selected = -1;
            _view.Refresh(_hintPiece, Selected, 0f);
            if (Session.Solved) _view.Celebrate();
            Changed?.Invoke();
        }

        void Nudge(int piece) => _view.Nudge(piece);

        // ---------------------------------------------------------------------------------------------------- Input

        /// <summary>The board cell under a screen point (the Atölye places pieces with it); false outside the board.</summary>
        public bool CellAt(Vector2 screen, out int x, out int y)
        {
            x = y = -1;
            return Session != null && Cell(screen, out x, out y);
        }

        bool Cell(Vector2 screen, out int x, out int y)
        {
            x = y = -1;
            if (_view?.Root == null || cam == null) return false;
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(_view.Root.up, _view.Root.position + _view.Root.up * 0.12f);
            if (!plane.Raycast(ray, out float d)) return false;
            var local = _view.Root.InverseTransformPoint(ray.GetPoint(d));
            return LightRaySolver.LocalToCell(Session.Board.Width, Session.Board.Height, local, out x, out y);
        }

        int PieceUnder(Vector2 screen)
        {
            if (cam == null || _view == null) return -1;
            var ray = cam.ScreenPointToRay(screen);
            int count = Physics.RaycastNonAlloc(ray, _hits, 500f);
            float best = float.MaxValue;
            int piece = -1;
            for (int i = 0; i < count; i++)
            {
                var h = _hits[i];
                int p = _view.PieceOf(h.collider);
                if (p >= 0 && h.distance < best)
                {
                    best = h.distance;
                    piece = p;
                }
            }
            // A tap on a cell holding a carried glass or ice counts too (their colliders move with them).
            if (piece < 0 && Cell(screen, out int x, out int y)) piece = Session.Board.PieceAt(x, y);
            return piece;
        }

        /// <summary>Finger down on the board (the UI already checked nothing of its own is under it).</summary>
        public void Press(Vector2 screen)
        {
            if (Session == null || Session.Solved) return;
            _pressed = true;
            _pressAt = screen;
            _pressPiece = PieceUnder(screen);
        }

        /// <summary>Finger up: a short press is a tap, a longer slide is a drag from the pressed piece.</summary>
        public void Release(Vector2 screen)
        {
            if (!_pressed || Session == null || Session.Solved) return;
            _pressed = false;
            var delta = screen - _pressAt;
            bool drag = delta.magnitude >= MirrorController.DragThresholdPixels;
            var board = Session.Board;
            var pieces = board.Level.Pieces;

            if (drag && _pressPiece >= 0)
            {
                var p = pieces[_pressPiece];
                if (p.CanSlide)
                {
                    TryMove(Move.Slide(_pressPiece, DragDir(_pressAt, screen)));
                    return;
                }
                if (p.CanCarry)
                {
                    if (Cell(screen, out int tx, out int ty)) TryMove(Move.Place(_pressPiece, ty * board.Width + tx));
                    return;
                }
                if (p.CanTouch)
                {
                    TryMove(Move.Rotate(_pressPiece));
                    return;
                }
            }
            if (!drag) Tap(screen);
        }

        /// <summary>The board direction of a drag, judged on screen against where the board's axes point.</summary>
        Dir DragDir(Vector2 from, Vector2 to)
        {
            var o = cam.WorldToScreenPoint(_view.Root.position);
            var east = (Vector2)(cam.WorldToScreenPoint(_view.Root.position + _view.Root.right) - o);
            var north = (Vector2)(cam.WorldToScreenPoint(_view.Root.position + _view.Root.forward) - o);
            var d = to - from;
            float e = Vector2.Dot(d, east.normalized), n = Vector2.Dot(d, north.normalized);
            return Mathf.Abs(e) >= Mathf.Abs(n) ? (e > 0 ? Dir.E : Dir.W) : (n > 0 ? Dir.N : Dir.S);
        }

        void Tap(Vector2 screen)
        {
            var board = Session.Board;
            var pieces = board.Level.Pieces;
            int piece = PieceUnder(screen);
            bool inside = Cell(screen, out int x, out int y);

            // Ice picked up: the next tap gives the direction to push it.
            if (Selected >= 0 && pieces[Selected].CanSlide && piece != Selected)
            {
                if (!inside) return;
                var (ix, iy) = board.PositionOf(Selected);
                int dx = x - ix, dy = y - iy;
                if (dx == 0 && dy == 0) return;
                TryMove(Move.Slide(Selected, Mathf.Abs(dx) >= Mathf.Abs(dy) ? (dx > 0 ? Dir.E : Dir.W) : (dy > 0 ? Dir.N : Dir.S)));
                return;
            }

            if (piece >= 0 && (pieces[piece].CanCarry || pieces[piece].CanSlide))
            {
                Selected = Selected == piece ? -1 : piece;
                if (Selected >= 0) Notice?.Invoke(pieces[piece].CanSlide ? "UI_LEVEL_PUSH" : "UI_LEVEL_CARRY");
                _view.Refresh(HintPiece, Selected, 1f);
                return;
            }

            if (Selected >= 0)
            {
                if (inside) TryMove(Move.Place(Selected, y * board.Width + x));
                return;
            }

            if (piece >= 0 && pieces[piece].CanDim)
            {
                DimTarget = piece;
                if (!pieces[piece].CanTouch)
                {
                    TryMove(Move.Dim(piece));
                    return;
                }
            }

            if (piece >= 0) TryMove(Move.Rotate(piece));
        }

        // Animations and the mark's pulse run per frame; the board itself redraws on moves only (PuzzleView.Refresh).
        void Update()
        {
            if (Session == null || _view == null) return;
            _view.Tick(Time.unscaledDeltaTime);
            if (_hintPiece < 0 && Selected < 0) return;
            _pulseTime += Time.unscaledDeltaTime;
            _view.Pulse(ReducedMotion ? 1f : 0.5f + 0.5f * Mathf.Sin(_pulseTime * 6f));
        }
    }
}
