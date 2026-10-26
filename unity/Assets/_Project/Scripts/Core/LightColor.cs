namespace Lumo.Core
{
    /// <summary>
    /// Light colors as a bit mask of the three primaries (red, yellow, blue),
    /// so mixing two beams is a bitwise OR.
    /// </summary>
    public enum LightColor : byte
    {
        None = 0,
        Red = 1,
        Yellow = 2,
        Orange = Red | Yellow,
        Blue = 4,
        Purple = Red | Blue,
        Green = Yellow | Blue,
        White = Red | Yellow | Blue,
    }

    public static class LightColors
    {
        public static LightColor Mix(LightColor a, LightColor b) => a | b;

        /// <summary>A white lamp accepts any light; a colored lamp needs exactly its color.</summary>
        public static bool Satisfies(LightColor required, LightColor received) =>
            required == LightColor.White ? received != LightColor.None : received == required;

        public static bool TryParse(string s, out LightColor c)
        {
            switch (s)
            {
                case "white": c = LightColor.White; return true;
                case "red": c = LightColor.Red; return true;
                case "yellow": c = LightColor.Yellow; return true;
                case "blue": c = LightColor.Blue; return true;
                case "orange": c = LightColor.Orange; return true;
                case "green": c = LightColor.Green; return true;
                case "purple": c = LightColor.Purple; return true;
                default: c = LightColor.None; return false;
            }
        }
    }
}
