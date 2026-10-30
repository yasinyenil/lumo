using System;
using System.Collections.Generic;
using Lumo.Core;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// Generated nicknames: adjective + animal + two digits ("Cesur Martı 42"). Players never type a name (docs/10).
    /// Stored as keys ("NAME_ADJ_03:NAME_ANIMAL_07:42") so the name reads right in either language.
    /// </summary>
    public static class Nicknames
    {
        public const int Adjectives = 12;
        public const int Animals = 12;

        public static string Generate(Random rng) =>
            $"NAME_ADJ_{rng.Next(1, Adjectives + 1):00}:NAME_ANIMAL_{rng.Next(1, Animals + 1):00}:{rng.Next(10, 100)}";

        public static string Display(LocTable loc, string nickname)
        {
            var parts = (nickname ?? "").Split(':');
            if (parts.Length != 3) return nickname ?? "";
            return $"{loc.Get(parts[0])} {loc.Get(parts[1])} {parts[2]}";
        }
    }

    /// <summary>
    /// Parent gate (docs/08): a multiplication asked in words, answered on a keypad whose digits are shuffled.
    /// </summary>
    public sealed class ParentalGate
    {
        public ParentalGate(Random rng)
        {
            A = rng.Next(3, 10);
            B = rng.Next(3, 10);
            var digits = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            for (int i = digits.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (digits[i], digits[j]) = (digits[j], digits[i]);
            }
            Keypad = digits;
        }

        public int A { get; }
        public int B { get; }
        public IReadOnlyList<int> Keypad { get; }
        public string Entered { get; private set; } = "";

        /// <summary>Number word keys for the question, e.g. UI_NUM_7.</summary>
        public string KeyA => $"UI_NUM_{A}";
        public string KeyB => $"UI_NUM_{B}";

        public void Press(int digit)
        {
            if (Entered.Length < 2 && digit >= 0 && digit <= 9) Entered += digit.ToString();
        }

        public void Clear() => Entered = "";

        public bool IsCorrect => Entered == (A * B).ToString();
    }

    public static class Profiles
    {
        /// <summary>Players on one device: a family (docs/04 "Aile Modu", 2–4 profiles), and one row on the screen.</summary>
        public const int Max = 4;

        public static bool CanAdd(SaveData save) => save.Profiles.Count < Max;

        /// <summary>Creates a profile for the age band from the gate and makes it active; null when the device is full.</summary>
        public static ProfileData Create(SaveData save, AgeBand band, Random rng)
        {
            if (!CanAdd(save)) return null;
            var id = "p" + (save.Profiles.Count + 1) + "_" + rng.Next(1000, 10000);
            var profile = Progression.NewProfile(id, Nicknames.Generate(rng), band);
            save.Profiles.Add(profile);
            save.ActiveProfileId = id;
            return profile;
        }
    }
}
