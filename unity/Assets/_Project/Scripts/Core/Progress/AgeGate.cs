namespace Lumo.Core
{
    /// <summary>Things a child profile reaches only through the parent gate (docs/10).</summary>
    public enum GatedFeature
    {
        Store,
        AccountLink,
        Duel,
        ExternalLink,
    }

    /// <summary>The age-band rules from docs/10-cocuk-guvenligi-gizlilik.md.</summary>
    public static class AgeGate
    {
        public const int DefaultConsentAge = 13;

        /// <summary>
        /// Only the year is asked, so the player is either (year - birthYear - 1) or (year - birthYear) years old.
        /// When that range crosses the consent age the player is treated as the younger age.
        /// </summary>
        public static AgeBand FromBirthYear(int birthYear, int currentYear, int consentAge = DefaultConsentAge)
        {
            if (birthYear <= 0 || birthYear > currentYear) return AgeBand.Unknown;
            int youngestPossibleAge = currentYear - birthYear - 1;
            return youngestPossibleAge < consentAge ? AgeBand.Under13 : AgeBand.ThirteenPlus;
        }

        /// <summary>Unknown counts as a child until the gate is answered.</summary>
        public static bool IsChild(AgeBand band) => band != AgeBand.ThirteenPlus;

        /// <summary>Children start in Hikâye, everyone else in Macera; Usta is a choice (docs/04).</summary>
        public static PlayMode DefaultMode(AgeBand band) => IsChild(band) ? PlayMode.Explore : PlayMode.Adventure;

        /// <summary>Hikâye → Macera → Usta → Hikâye, for the settings switch.</summary>
        public static PlayMode NextMode(PlayMode mode) =>
            mode == PlayMode.Explore ? PlayMode.Adventure : mode == PlayMode.Adventure ? PlayMode.Master : PlayMode.Explore;

        /// <summary>Analytics may run only for 13+, and then only with consent.</summary>
        public static bool AnalyticsAllowed(AgeBand band, bool consentGiven) => band == AgeBand.ThirteenPlus && consentGiven;

        public static bool NeedsParentGate(AgeBand band, GatedFeature feature) => IsChild(band);
    }
}
