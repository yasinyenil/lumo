using Lumo.Core;

namespace Lumo.Core.Tests
{
    static class TestLevels
    {
        public static LevelData Make(int w, int h, params PieceData[] pieces)
        {
            var level = new LevelData { Id = "01-99", Island = 1, Width = w, Height = h };
            level.Pieces.AddRange(pieces);
            return level;
        }

        /// <summary>The 01-03 example from docs/05: two "\" mirrors that both need flipping.</summary>
        public static LevelData DocExample() => Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.Mirror(2, 3, 1),
            PieceData.Wall(2, 0),
            PieceData.Mirror(2, 6, 1),
            PieceData.Lamp(4, 6));
    }
}
