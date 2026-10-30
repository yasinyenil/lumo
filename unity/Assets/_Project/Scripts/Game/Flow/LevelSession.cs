using System.Collections.Generic;
using System.Threading.Tasks;
using Lumo.Core;

namespace Lumo.Game.Flow
{
    public enum HintAccess
    {
        /// <summary>Hikâye or Macera, or Usta's one free hint for this level.</summary>
        Free,
        /// <summary>Master mode, paid with crystal dust.</summary>
        Paid,
        /// <summary>Master mode, free hint used and not enough dust.</summary>
        NotEnoughDust,
    }

    /// <summary>
    /// One attempt at a level: the board, the clock, the hint policy (docs/04 "Zorluk katmanları") and recording the
    /// result. The UI feeds it taps and frame time; nothing here touches Unity.
    /// </summary>
    public sealed class LevelSession
    {
        readonly List<Move> _moves = new List<Move>();
        readonly int _autoHintMs;
        bool _freeHintUsed;
        bool _autoHintGiven;

        public LevelSession(LevelData level, ProfileData profile, int autoHintSeconds)
        {
            Level = level;
            Profile = profile;
            Board = new Board(level);
            _autoHintMs = autoHintSeconds * 1000;
            CheckSpark();
        }

        public LevelData Level { get; }
        public ProfileData Profile { get; }
        public Board Board { get; }
        public bool IsMaster => Profile.Mode == PlayMode.Master;

        /// <summary>The beam has crossed the level's spark during this attempt (docs/04 "Kıvılcım").</summary>
        public bool SparkSeen { get; private set; }

        /// <summary>The spark is lit right now (the 3D spark glows).</summary>
        public bool SparkLit => Level.HasSpark && Board.Simulate().Crosses(Level.SparkX, Level.SparkY);

        void CheckSpark()
        {
            if (SparkLit) SparkSeen = true;
        }

        /// <summary>A design from the Atölye: played for fun, nothing recorded.</summary>
        public bool IsWorkshop => Workshop.TryParseId(Level.Id, out _);

        /// <summary>Today's "Günlük Işık" rather than a story or Master level.</summary>
        public bool IsDaily => DailyPuzzle.IsDailyId(Level.Id);

        /// <summary>Macera and Usta count moves and give stars; Hikâye keeps the counter hidden.</summary>
        public bool CountsMoves => Profile.Mode != PlayMode.Explore;

        /// <summary>Time on the level; it keeps running through Reset (docs/04 "Hamle tanımı").</summary>
        public int ElapsedMs { get; private set; }

        /// <summary>Time since the last move, for the 5 s tutorial bubble and Explore's auto hint.</summary>
        public int IdleMs { get; private set; }

        public int MoveCount => _moves.Count;
        public int HintsUsed { get; private set; }

        /// <summary>
        /// How far the hints at this position have gone (docs/04 "İpucu sistemi"): 0 none, 1 the next piece glows,
        /// 2 its ghost shows the right turn or place, 3 (Hikâye only) the step is played for the player. Asking again
        /// without moving goes one further; the player's own move starts over at 1.
        /// </summary>
        public int HintTier { get; private set; }

        /// <summary>The highest tier this mode reaches: playing steps for the player is for Hikâye only.</summary>
        public int MaxHintTier => Profile.Mode == PlayMode.Explore ? 3 : 2;
        public bool Solved { get; private set; }
        public LevelOutcome Outcome { get; private set; }

        public void Tick(int deltaMs)
        {
            if (Solved || deltaMs <= 0) return;
            ElapsedMs += deltaMs;
            IdleMs += deltaMs;
        }

        /// <summary>Applies a move; on the solving move records the result in the profile.</summary>
        /// <param name="fromHint">The tier-3 hint played it: the hint tier stays, so the next hint plays the next step.</param>
        public bool TryMove(Move move, bool fromHint = false)
        {
            if (Solved || !Board.TryApply(move)) return false;
            _moves.Add(move);
            CheckSpark();
            int tier = HintTier;
            Active();
            if (fromHint) HintTier = tier;
            if (Board.IsSolved)
            {
                Solved = true;
                Outcome = IsWorkshop
                    ? Progression.Preview(Profile, Level, _moves.Count)
                    : IsDaily
                    ? DailyProgress.Complete(Profile, Level, _moves, ElapsedMs)
                    : Progression.Complete(Profile, Level, _moves, ElapsedMs, HintsUsed, SparkSeen);
            }
            return true;
        }

        public bool Undo()
        {
            if (Solved || !Board.Undo()) return false;
            _moves.RemoveAt(_moves.Count - 1);
            Active();
            return true;
        }

        public void Reset()
        {
            if (Solved) return;
            Board.Reset();
            _moves.Clear();
            Active();
        }

        // The player did something: a new pause starts, which may earn a new auto hint.
        void Active()
        {
            IdleMs = 0;
            _autoHintGiven = false;
            HintTier = 0;
        }

        /// <summary>Hikâye offers a hint by itself after the configured idle time, once per pause.</summary>
        public bool AutoHintDue => Profile.Mode == PlayMode.Explore && !Solved && !_autoHintGiven && _autoHintMs > 0 && IdleMs >= _autoHintMs;

        public void AutoHintShown()
        {
            _autoHintGiven = true;
        }

        /// <summary>Asks for a hint and pays for it if needed. Call ComputeHint only when this is not NotEnoughDust.</summary>
        public HintAccess RequestHint()
        {
            if (!IsMaster) return Grant(HintAccess.Free);
            if (!_freeHintUsed)
            {
                _freeHintUsed = true;
                return Grant(HintAccess.Free);
            }
            return Progression.TrySpendForHint(Profile) ? Grant(HintAccess.Paid) : HintAccess.NotEnoughDust;
        }

        HintAccess Grant(HintAccess access)
        {
            HintsUsed++;
            if (HintTier < MaxHintTier) HintTier++;
            _autoHintGiven = false;
            return access;
        }

        public bool FreeHintLeft => !IsMaster || !_freeHintUsed;

        /// <summary>The next move of a shortest solution from here, computed off the main thread (CLAUDE.md).</summary>
        public Task<Move?> ComputeHint()
        {
            var level = Level;
            var states = Board.CopyStates();
            return Task.Run(() =>
            {
                var r = Solver.Solve(level, states);
                return r.Solvable && r.Solution.Count > 0 ? r.Solution[0] : (Move?)null;
            });
        }
    }
}
