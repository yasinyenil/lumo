using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    public readonly struct LevelHint
    {
        public readonly int PieceIndex;
        public readonly int TargetState;

        public LevelHint(int pieceIndex, int targetState)
        {
            PieceIndex = pieceIndex;
            TargetState = targetState;
        }
    }

    /// <summary>A level as authored in Assets/Levels/*.json. See docs/05-seviye-tasarimi.md.</summary>
    public sealed class LevelData
    {
        public string Id { get; set; } = "";
        public int Version { get; set; } = 1;
        public int Island { get; set; }
        public string TitleKey { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        /// <summary>Minimum move count written by the validator; -1 when not set yet.</summary>
        public int Par { get; set; } = -1;

        /// <summary>Two-star tolerance; -1 means use the default.</summary>
        public int Slack { get; set; } = -1;

        public List<string> Mechanics { get; set; } = new List<string>();
        public List<PieceData> Pieces { get; set; } = new List<PieceData>();
        public List<LevelHint> Hints { get; set; } = new List<LevelHint>();
        public string StoryTrigger { get; set; }

        /// <summary>
        /// The optional spark (docs/04 "Kıvılcım"): an empty cell a beam may cross at the moment of solving, for a
        /// small reward. -1 when the level has none. Placed by tools/level-validator --sparks.
        /// </summary>
        public int SparkX { get; set; } = -1;
        public int SparkY { get; set; } = -1;
        public bool HasSpark => SparkX >= 0 && SparkY >= 0;

        /// <summary>Glass may only be put down on Slot pieces when the level has any.</summary>
        public bool HasSlots
        {
            get
            {
                foreach (var p in Pieces)
                    if (p.Type == PieceType.Slot) return true;
                return false;
            }
        }

        /// <summary>The level has a clock button (Move.Wait): it has at least one timed lamp.</summary>
        public bool HasClock
        {
            get
            {
                foreach (var p in Pieces)
                    if (p.Type == PieceType.TimedLamp) return true;
                return false;
            }
        }

        public bool HasGates
        {
            get
            {
                foreach (var p in Pieces)
                    if (p.Type == PieceType.Gate) return true;
                return false;
            }
        }

        /// <summary>The level has a dimmable source, so the HUD shows the intensity control.</summary>
        public bool HasDimmer
        {
            get
            {
                foreach (var p in Pieces)
                    if (p.CanDim) return true;
                return false;
            }
        }

        /// <summary>Index of the gate numbered <paramref name="order"/>, or -1.</summary>
        public int GateWithOrder(int order)
        {
            for (int i = 0; i < Pieces.Count; i++)
                if (Pieces[i].Type == PieceType.Gate && Pieces[i].Order == order) return i;
            return -1;
        }

        /// <summary>How many values piece <paramref name="i"/>'s state can take; a movable glass can be on any cell.</summary>
        public int StateCountOf(int i) => Pieces[i].CanCarry || Pieces[i].CanSlide ? Width * Height : Pieces[i].StateCount;

        /// <summary>A glass or ice block starts on its own cell (y * width + x); other pieces as PieceData.InitialState.</summary>
        public int InitialStateOf(int i) =>
            Pieces[i].IsMobile ? Pieces[i].Y * Width + Pieces[i].X : Pieces[i].InitialState;

        public int EffectiveSlack(int par) => Slack >= 0 ? Slack : Math.Max(1, (par + 1) / 2);
    }

    public sealed class LevelFormatException : Exception
    {
        public LevelFormatException(string message) : base(message) { }
    }
}
