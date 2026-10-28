namespace Lumo.Core
{
    /// <summary>Grid direction. Y grows upwards, so N is +y.</summary>
    public enum Dir
    {
        N = 0,
        E = 1,
        S = 2,
        W = 3,
    }

    public static class DirExtensions
    {
        public static int Dx(this Dir d) => d == Dir.E ? 1 : d == Dir.W ? -1 : 0;

        public static int Dy(this Dir d) => d == Dir.N ? 1 : d == Dir.S ? -1 : 0;

        public static Dir RotateCw(this Dir d) => (Dir)(((int)d + 1) & 3);

        public static bool TryParse(string s, out Dir d)
        {
            switch (s)
            {
                case "N": d = Dir.N; return true;
                case "E": d = Dir.E; return true;
                case "S": d = Dir.S; return true;
                case "W": d = Dir.W; return true;
                default: d = Dir.N; return false;
            }
        }
    }
}
