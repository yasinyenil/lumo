namespace Lumo.Game.Flow
{
    /// <summary>
    /// The phone's own text size (Android font scale, iOS Dynamic Type) as the game's text step (docs/08): a player
    /// who reads with large text everywhere starts with large text here too. Only the first launch uses it; after
    /// that the setting is the player's.
    /// </summary>
    public static class TextSize
    {
        /// <summary>0 normal, 1 large, 2 extra large (Settings.TextScale) for a system scale (1 = default).</summary>
        public static int StepFor(float systemScale) => systemScale >= 1.35f ? 2 : systemScale >= 1.15f ? 1 : 0;
    }
}
