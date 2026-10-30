using System.Collections.Generic;
using Lumo.Core;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>One straight piece of a beam in world space, ready to draw.</summary>
    public readonly struct WorldRay
    {
        public readonly Vector3 From, To;
        public readonly LightColor Color;
        public readonly Intensity Intensity;

        public WorldRay(Vector3 from, Vector3 to, LightColor color, Intensity intensity)
        {
            From = from;
            To = to;
            Color = color;
            Intensity = intensity;
        }
    }

    /// <summary>
    /// Checks where the light goes and whether it reaches the targets, in world space. The rules are Lumo.Core's
    /// deterministic BeamTracer (the same one the solver, the server and the tests use); this only maps grid cells onto
    /// the island's plateau, so the 3D board can never disagree with par, hints or the leaderboard.
    /// </summary>
    public static class LightRaySolver
    {
        /// <summary>Height of beams above the tiles: Lumo's eyes and the middle of a mirror.</summary>
        public const float BeamHeight = 0.6f;

        public static BeamResult Trace(Board board) => board.Simulate();

        /// <summary>Every target is satisfied: lamps lit, gates open, Sisli and the sleepers at peace.</summary>
        public static bool Solved(Board board) => board.Simulate().IsSolved;

        /// <summary>A cell's center on the board, in the board root's local space (y up, grid y → +z).</summary>
        public static Vector3 CellToLocal(int width, int height, float x, float y, float lift = 0f) =>
            new Vector3(x - (width - 1) * 0.5f, lift, y - (height - 1) * 0.5f);

        /// <summary>The cell under a local point, or false when outside the grid.</summary>
        public static bool LocalToCell(int width, int height, Vector3 local, out int x, out int y)
        {
            x = Mathf.RoundToInt(local.x + (width - 1) * 0.5f);
            y = Mathf.RoundToInt(local.z + (height - 1) * 0.5f);
            return x >= 0 && y >= 0 && x < width && y < height;
        }

        /// <summary>The beam as world-space segments; a ray that stops or leaves the grid ends at the cell's edge.</summary>
        public static List<WorldRay> Rays(Board board, Transform root)
        {
            var list = new List<WorldRay>();
            Rays(board, board.Simulate(), root, list);
            return list;
        }

        /// <summary>Same, from a beam already traced, into a list the caller reuses (no allocation once it has grown).</summary>
        public static void Rays(Board board, BeamResult beam, Transform root, List<WorldRay> list)
        {
            list.Clear();
            var segments = beam.Segments;
            for (int i = 0; i < segments.Count; i++)
            {
                var s = segments[i];
                float ex = s.EndX, ey = s.EndY;
                if (s.End == BeamEnd.Blocked || s.End == BeamEnd.Exited)
                {
                    ex -= s.Dir.Dx() * 0.5f;
                    ey -= s.Dir.Dy() * 0.5f;
                }
                var from = root.TransformPoint(CellToLocal(board.Width, board.Height, s.StartX, s.StartY, BeamHeight));
                var to = root.TransformPoint(CellToLocal(board.Width, board.Height, ex, ey, BeamHeight));
                list.Add(new WorldRay(from, to, s.Color, s.Intensity));
            }
        }

        /// <summary>Yaw (degrees) that turns a model facing -z towards a grid direction.</summary>
        public static float YawFor(Dir d) => Mathf.Atan2(-d.Dx(), -d.Dy()) * Mathf.Rad2Deg;
    }
}
