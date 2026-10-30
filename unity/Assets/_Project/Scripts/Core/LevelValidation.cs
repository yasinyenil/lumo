using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Lumo.Core
{
    public sealed class LevelReport
    {
        public LevelData Level { get; }
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>Null when the level could not be built.</summary>
        public SolveResult Solve { get; internal set; }

        public bool IsValid => Errors.Count == 0;

        public LevelReport(LevelData level) => Level = level;
    }

    /// <summary>The design rules from docs/05-seviye-tasarimi.md that a machine can check.</summary>
    public static class LevelValidation
    {
        public const int MaxMovablePieces = 12;
        public const int MinWidth = 7, MinHeight = 5, MaxWidth = 11, MaxHeight = 8;

        static readonly Regex IdPattern = new Regex(@"^(\d{2})-(\d{2}|M\d+|N\d+)$");

        /// <summary>A spark must be lit within this many moves of the start (docs/04 "Kıvılcım").</summary>
        public const int SparkExtraMoves = 4;

        public static LevelReport Validate(LevelData level)
        {
            var report = new LevelReport(level);

            var id = IdPattern.Match(level.Id);
            if (!id.Success)
                report.Errors.Add($"id '{level.Id}' must look like 01-03, 03-M2 or 06-N1");
            else if (int.Parse(id.Groups[1].Value) != level.Island)
                report.Errors.Add($"island {level.Island} does not match id '{level.Id}'");

            if (level.Width < MinWidth || level.Height < MinHeight || level.Width > MaxWidth || level.Height > MaxHeight)
                report.Warnings.Add($"grid {level.Width}x{level.Height} is outside {MinWidth}x{MinHeight}..{MaxWidth}x{MaxHeight}");

            Board board;
            try
            {
                board = new Board(level);
            }
            catch (LevelFormatException e)
            {
                report.Errors.Add(e.Message);
                return report;
            }

            int sources = 0, lamps = 0, movable = 0;
            for (int i = 0; i < level.Pieces.Count; i++)
            {
                var p = level.Pieces[i];
                if (p.Type == PieceType.Source) sources++;
                if (p.IsTarget && p.Type != PieceType.Shade) lamps++;
                if (p.CanTouch || p.CanCarry || p.CanSlide || p.CanDim) movable++;
            }

            if (sources == 0) report.Errors.Add("no source");
            if (lamps == 0) report.Errors.Add("no lamp");
            if (movable == 0) report.Errors.Add("no movable piece");
            if (movable > MaxMovablePieces) report.Warnings.Add($"{movable} movable pieces (max {MaxMovablePieces})");

            foreach (var h in level.Hints)
            {
                if (h.PieceIndex < 0 || h.PieceIndex >= level.Pieces.Count || !board.IsMovable(h.PieceIndex))
                    report.Errors.Add($"hint points at piece {h.PieceIndex}, which is not movable");
                else if (h.TargetState < 0 || h.TargetState >= level.StateCountOf(h.PieceIndex))
                    report.Errors.Add($"hint target state {h.TargetState} is out of range for piece {h.PieceIndex}");
            }

            if (report.Errors.Count > 0) return report;

            if (board.IsSolved)
            {
                report.Errors.Add("level is already solved in its starting state");
                return report;
            }

            var solve = Solver.Solve(level);
            report.Solve = solve;

            if (!solve.Solvable)
            {
                report.Errors.Add(solve.HitStateLimit
                    ? $"solver gave up after {solve.ExploredStates} states"
                    : "level cannot be solved");
                return report;
            }

            if (level.Par < 0)
                report.Warnings.Add($"par is not set; solver found {solve.Par}");
            else if (level.Par != solve.Par)
                report.Errors.Add($"par is {level.Par} but the solver found {solve.Par}");

            if (level.HasSpark)
            {
                if (level.SparkX >= level.Width || level.SparkY >= level.Height)
                    report.Errors.Add($"spark ({level.SparkX},{level.SparkY}) is outside the grid");
                else if (Board.BuildCellIndex(level)[level.SparkY * level.Width + level.SparkX] >= 0)
                    report.Errors.Add($"spark ({level.SparkX},{level.SparkY}) is on a piece");
                else
                {
                    int reach = Solver.SparkReach(level, SparkExtraMoves)[level.SparkY * level.Width + level.SparkX];
                    if (reach < 0) report.Errors.Add($"no beam reaches the spark within {SparkExtraMoves} moves");
                    else if (reach == 0) report.Errors.Add("the spark is lit before the first move");
                }
            }

            return report;
        }
    }
}
