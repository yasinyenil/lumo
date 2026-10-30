using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>Result of spending crystal dust on a costume or a shore decoration.</summary>
    public enum BuyResult
    {
        Bought,
        AlreadyOwned,
        NotEnoughDust,
        /// <summary>Not sold for dust: a store pack, the supporter costume, or an island keepsake.</summary>
        NotForDust,
        Unknown,
    }

    public enum CostumeSource { Free, Dust, Pack1, Pack2, Supporter }

    public sealed class CostumeInfo
    {
        public string Id { get; }
        public CostumeSource Source { get; }
        public int Price { get; }

        public CostumeInfo(string id, CostumeSource source, int price = 0)
        {
            Id = id;
            Source = source;
            Price = price;
        }

        /// <summary>Loc key of the costume's name.</summary>
        public string NameKey => $"UI_COSTUME_{Id.ToUpperInvariant()}";
    }

    /// <summary>
    /// Lumo's costumes (docs/04 "Ekonomi", docs/11): accessories only, all predefined (docs/10, no user-made avatars).
    /// Four are bought with crystal dust (100–400), so there is always a way without money; the store packs and the
    /// supporter costume stay in the catalog for when the store opens, and the game shows only what can be reached.
    /// </summary>
    public static class Wardrobe
    {
        public const string Default = "default";

        public static readonly CostumeInfo[] All =
        {
            new CostumeInfo(Default, CostumeSource.Free),
            new CostumeInfo("captain", CostumeSource.Dust, 100),
            new CostumeInfo("flowers", CostumeSource.Dust, 200),
            new CostumeInfo("scarf", CostumeSource.Dust, 300),
            new CostumeInfo("crown", CostumeSource.Dust, 400),
            new CostumeInfo("pirate", CostumeSource.Pack1),
            new CostumeInfo("astronaut", CostumeSource.Pack1),
            new CostumeInfo("chef", CostumeSource.Pack1),
            new CostumeInfo("wizard", CostumeSource.Pack1),
            new CostumeInfo("dino", CostumeSource.Pack2),
            new CostumeInfo("bee", CostumeSource.Pack2),
            new CostumeInfo("snowflake", CostumeSource.Pack2),
            new CostumeInfo("knight", CostumeSource.Pack2),
            new CostumeInfo("gold", CostumeSource.Supporter),
        };

        public static CostumeInfo Find(string id)
        {
            foreach (var c in All)
                if (c.Id == id) return c;
            return null;
        }

        public static bool Owns(ProfileData profile, string id)
        {
            var c = Find(id);
            return c != null && (c.Source == CostumeSource.Free || profile.Costumes.Contains(id));
        }

        /// <summary>Costumes to show in the wardrobe now: the free one, the dust ones and anything owned.</summary>
        public static List<CostumeInfo> Shown(ProfileData profile)
        {
            var list = new List<CostumeInfo>();
            foreach (var c in All)
                if (c.Source == CostumeSource.Free || c.Source == CostumeSource.Dust || Owns(profile, c.Id)) list.Add(c);
            return list;
        }

        public static BuyResult TryBuy(ProfileData profile, string id)
        {
            var c = Find(id);
            if (c == null) return BuyResult.Unknown;
            if (Owns(profile, id)) return BuyResult.AlreadyOwned;
            if (c.Source != CostumeSource.Dust) return BuyResult.NotForDust;
            if (profile.Dust < c.Price) return BuyResult.NotEnoughDust;
            profile.Dust -= c.Price;
            profile.Costumes.Add(id);
            return BuyResult.Bought;
        }

        /// <summary>Puts on an owned costume; false when it is not owned.</summary>
        public static bool Wear(ProfileData profile, string id)
        {
            if (!Owns(profile, id)) return false;
            profile.Costume = id;
            return true;
        }

        /// <summary>The costume to draw: the worn one, or the default when the save names something unknown or unowned.</summary>
        public static string Worn(ProfileData profile) => profile != null && Owns(profile, profile.Costume) ? profile.Costume : Default;
    }

    public enum ShoreSource { Keepsake, Dust }

    public sealed class ShoreItemInfo
    {
        public string Id { get; }
        public ShoreSource Source { get; }

        /// <summary>Keepsakes: the island whose restoration gives it.</summary>
        public int Island { get; }

        public int Price { get; }

        public ShoreItemInfo(string id, ShoreSource source, int island = 0, int price = 0)
        {
            Id = id;
            Source = source;
            Island = island;
            Price = price;
        }

        public string NameKey => $"UI_SHORE_ITEM_{Id.ToUpperInvariant()}";
    }

    /// <summary>
    /// "Lumo'nun Kıyısı" (docs/12 v2.1): the beach where Lumo was born, which the player decorates. Each restored island
    /// leaves a keepsake (its coral, pumpkin, cactus…); more decorations are bought with crystal dust, a place to spend
    /// it that is never sold for money (docs/11). Eight spots; any owned item can stand in any spot, more than once.
    /// </summary>
    public static class Shore
    {
        public const int Slots = 8;

        public static readonly ShoreItemInfo[] All =
        {
            new ShoreItemInfo("coral", ShoreSource.Keepsake, island: 1),
            new ShoreItemInfo("pumpkin", ShoreSource.Keepsake, island: 2),
            new ShoreItemInfo("cactus", ShoreSource.Keepsake, island: 3),
            new ShoreItemInfo("pine", ShoreSource.Keepsake, island: 4),
            new ShoreItemInfo("ice", ShoreSource.Keepsake, island: 5),
            new ShoreItemInfo("crystal", ShoreSource.Keepsake, island: 6),
            new ShoreItemInfo("clock", ShoreSource.Keepsake, island: 7),
            new ShoreItemInfo("flower", ShoreSource.Dust, price: 40),
            new ShoreItemInfo("shell", ShoreSource.Dust, price: 40),
            new ShoreItemInfo("mailbox", ShoreSource.Dust, price: 80),
            new ShoreItemInfo("tree", ShoreSource.Dust, price: 100),
            new ShoreItemInfo("palm", ShoreSource.Dust, price: 120),
            new ShoreItemInfo("lamp", ShoreSource.Dust, price: 150),
            new ShoreItemInfo("crab", ShoreSource.Dust, price: 200),
        };

        public static ShoreItemInfo Find(string id)
        {
            foreach (var i in All)
                if (i.Id == id) return i;
            return null;
        }

        /// <summary>An island counts as restored once its last level is solved (its lighthouse burns, docs/02).</summary>
        public static bool IslandRestored(ProfileData profile, int island) =>
            profile.Levels.TryGetValue(Progression.LevelId(island, Progression.LevelsPerIsland), out var r) && r.Solved;

        public static bool Owns(ProfileData profile, string id)
        {
            var item = Find(id);
            if (item == null) return false;
            return item.Source == ShoreSource.Keepsake ? IslandRestored(profile, item.Island) : profile.ShoreItems.Contains(id);
        }

        public static BuyResult TryBuy(ProfileData profile, string id)
        {
            var item = Find(id);
            if (item == null) return BuyResult.Unknown;
            if (Owns(profile, id)) return BuyResult.AlreadyOwned;
            if (item.Source != ShoreSource.Dust) return BuyResult.NotForDust;
            if (profile.Dust < item.Price) return BuyResult.NotEnoughDust;
            profile.Dust -= item.Price;
            profile.ShoreItems.Add(id);
            return BuyResult.Bought;
        }

        /// <summary>The eight spots, "" where empty; always exactly <see cref="Slots"/> long.</summary>
        public static string[] Layout(ProfileData profile)
        {
            var slots = new string[Slots];
            for (int i = 0; i < Slots; i++)
            {
                var id = i < profile.ShoreLayout.Count ? profile.ShoreLayout[i] : "";
                // A keepsake whose island is no longer counted (an older save) is simply not shown.
                slots[i] = !string.IsNullOrEmpty(id) && Owns(profile, id) ? id : "";
            }
            return slots;
        }

        /// <summary>Puts an owned item in a spot, or empties it with "" / null. False when not allowed.</summary>
        public static bool Place(ProfileData profile, int slot, string id)
        {
            if (slot < 0 || slot >= Slots) return false;
            if (!string.IsNullOrEmpty(id) && !Owns(profile, id)) return false;
            while (profile.ShoreLayout.Count < Slots) profile.ShoreLayout.Add("");
            profile.ShoreLayout[slot] = id ?? "";
            return true;
        }
    }
}
