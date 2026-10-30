using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Lumo.Core
{
    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(string message) : base(message) { }
    }

    /// <summary>
    /// The save file: <c>{"schemaVersion": n, "checksum": sha256(data), "data": {...}}</c>.
    /// Keys are written sorted, so the same SaveData always gives the same text and checksum.
    /// </summary>
    public static class SaveJson
    {
        public static string Write(SaveData save)
        {
            var data = ToObject(save);
            var root = new Dictionary<string, object>
            {
                ["schemaVersion"] = (long)save.SchemaVersion,
                ["checksum"] = Checksum(MiniJson.Write(data)),
                ["data"] = data,
            };
            return MiniJson.Write(root);
        }

        /// <summary>Reads a save, checking the checksum and migrating older schemas. Throws SaveFormatException.</summary>
        public static SaveData Read(string json)
        {
            Dictionary<string, object> root;
            try
            {
                root = MiniJson.Parse(json) as Dictionary<string, object>;
            }
            catch (FormatException e)
            {
                throw new SaveFormatException("save is not valid JSON: " + e.Message);
            }
            if (root == null) throw new SaveFormatException("save root must be an object");

            int schema = (int)Long(root, "schemaVersion", 0);
            if (schema < 1) throw new SaveFormatException("save has no schemaVersion");
            if (schema > SaveData.CurrentSchemaVersion)
                throw new SaveFormatException($"save schema {schema} is newer than this app ({SaveData.CurrentSchemaVersion})");

            if (!(root.TryGetValue("data", out var dataObj) && dataObj is Dictionary<string, object> data))
                throw new SaveFormatException("save has no data");
            if (!(root.TryGetValue("checksum", out var sum) && sum is string checksum) || checksum != Checksum(MiniJson.Write(data)))
                throw new SaveFormatException("save checksum does not match");

            SaveMigrations.Migrate(data, schema);
            return FromObject(data);
        }

        static string Checksum(string text)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (var b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        static Dictionary<string, object> ToObject(SaveData save)
        {
            var profiles = new List<object>();
            foreach (var p in save.Profiles)
            {
                var levels = new Dictionary<string, object>();
                foreach (var kv in p.Levels)
                {
                    var r = kv.Value;
                    levels[kv.Key] = new Dictionary<string, object>
                    {
                        ["solved"] = r.Solved,
                        ["stars"] = (long)r.Stars,
                        ["bestMoves"] = (long)r.BestMoves,
                        ["bestTimeMs"] = (long)r.BestTimeMs,
                        ["version"] = (long)r.Version,
                        ["skipped"] = r.Skipped,
                        ["threeStarRewarded"] = r.ThreeStarRewarded,
                        ["noHint"] = r.NoHint,
                        ["spark"] = r.Spark,
                    };
                }

                var dailies = new Dictionary<string, object>();
                foreach (var kv in p.Dailies)
                    dailies[kv.Key] = new Dictionary<string, object>
                    {
                        ["moves"] = (long)kv.Value.Moves,
                        ["timeMs"] = (long)kv.Value.TimeMs,
                        ["stars"] = (long)kv.Value.Stars,
                    };

                var costumes = new List<string>(p.Costumes);
                costumes.Sort(string.CompareOrdinal);
                var shoreItems = new List<string>(p.ShoreItems);
                shoreItems.Sort(string.CompareOrdinal);

                var achievements = new List<string>(p.Achievements);
                achievements.Sort(string.CompareOrdinal);
                var seen = new List<string>(p.SeenScenes);
                seen.Sort(string.CompareOrdinal);

                var pending = new List<object>();
                foreach (var s in p.PendingScores)
                {
                    var solution = new List<object>();
                    foreach (var m in s.Solution) solution.Add(new List<object> { (long)m.PieceIndex, (long)m.Kind, (long)m.Arg });
                    pending.Add(new Dictionary<string, object>
                    {
                        ["levelId"] = s.LevelId,
                        ["version"] = (long)s.Version,
                        ["moves"] = (long)s.Moves,
                        ["timeMs"] = (long)s.TimeMs,
                        ["attempts"] = (long)s.Attempts,
                        ["solution"] = solution,
                    });
                }

                profiles.Add(new Dictionary<string, object>
                {
                    ["id"] = p.Id,
                    ["nickname"] = p.Nickname,
                    ["ageBand"] = p.AgeBand.ToString(),
                    ["mode"] = p.Mode.ToString(),
                    ["costume"] = p.Costume,
                    ["costumes"] = costumes,
                    ["shoreItems"] = shoreItems,
                    ["shoreLayout"] = new List<object>(p.ShoreLayout),
                    ["dust"] = (long)p.Dust,
                    ["levels"] = levels,
                    ["dailies"] = dailies,
                    ["achievements"] = achievements,
                    ["seenScenes"] = seen,
                    ["pendingScores"] = pending,
                    ["workshop"] = p.Workshop.ConvertAll(l => (object)Workshop.Encode(l)),
                });
            }

            var st = save.Settings;
            return new Dictionary<string, object>
            {
                ["profiles"] = profiles,
                ["activeProfileId"] = save.ActiveProfileId,
                ["allIslands"] = save.AllIslands,
                ["settings"] = new Dictionary<string, object>
                {
                    ["sound"] = st.Sound,
                    ["music"] = st.Music,
                    ["reducedMotion"] = st.ReducedMotion,
                    ["haptics"] = st.Haptics,
                    ["colorVision"] = (long)st.ColorVision,
                    ["textScale"] = (long)st.TextScale,
                    ["language"] = st.Language,
                },
            };
        }

        static SaveData FromObject(Dictionary<string, object> data)
        {
            var save = new SaveData
            {
                ActiveProfileId = Str(data, "activeProfileId", ""),
                AllIslands = Bool(data, "allIslands", false),
            };

            if (data.TryGetValue("settings", out var so) && so is Dictionary<string, object> s)
            {
                save.Settings = new Settings
                {
                    Sound = Bool(s, "sound", true),
                    Music = Bool(s, "music", true),
                    ReducedMotion = Bool(s, "reducedMotion", false),
                    Haptics = Bool(s, "haptics", true),
                    ColorVision = (int)Long(s, "colorVision", 0),
                    TextScale = (int)Long(s, "textScale", 0),
                    Language = Str(s, "language", "tr"),
                };
            }

            foreach (var po in List(data, "profiles"))
            {
                if (!(po is Dictionary<string, object> p)) throw new SaveFormatException("profile must be an object");
                var profile = new ProfileData
                {
                    Id = Str(p, "id", ""),
                    Nickname = Str(p, "nickname", ""),
                    AgeBand = Enum<AgeBand>(p, "ageBand"),
                    Mode = Enum<PlayMode>(p, "mode"),
                    Costume = Str(p, "costume", "default"),
                    Dust = (int)Long(p, "dust", 0),
                };

                if (p.TryGetValue("levels", out var lo) && lo is Dictionary<string, object> levels)
                {
                    foreach (var kv in levels)
                    {
                        if (!(kv.Value is Dictionary<string, object> r)) throw new SaveFormatException("level record must be an object");
                        profile.Levels[kv.Key] = new LevelRecord
                        {
                            Solved = Bool(r, "solved", false),
                            Stars = (int)Long(r, "stars", 0),
                            BestMoves = (int)Long(r, "bestMoves", -1),
                            BestTimeMs = (int)Long(r, "bestTimeMs", -1),
                            Version = (int)Long(r, "version", 0),
                            Skipped = Bool(r, "skipped", false),
                            ThreeStarRewarded = Bool(r, "threeStarRewarded", false),
                            NoHint = Bool(r, "noHint", false),
                            Spark = Bool(r, "spark", false),
                        };
                    }
                }

                if (p.TryGetValue("dailies", out var dobj) && dobj is Dictionary<string, object> dailies)
                {
                    foreach (var kv in dailies)
                    {
                        if (!(kv.Value is Dictionary<string, object> d)) throw new SaveFormatException("daily record must be an object");
                        profile.Dailies[kv.Key] = new DailyRecord
                        {
                            Moves = (int)Long(d, "moves", 0),
                            TimeMs = (int)Long(d, "timeMs", 0),
                            Stars = (int)Long(d, "stars", 0),
                        };
                    }
                }

                foreach (var c in List(p, "costumes"))
                    if (c is string costume) profile.Costumes.Add(costume);
                foreach (var si in List(p, "shoreItems"))
                    if (si is string item) profile.ShoreItems.Add(item);
                foreach (var spot in List(p, "shoreLayout"))
                    profile.ShoreLayout.Add(spot as string ?? "");

                foreach (var a in List(p, "achievements"))
                    if (a is string id) profile.Achievements.Add(id);
                foreach (var sc in List(p, "seenScenes"))
                    if (sc is string scene) profile.SeenScenes.Add(scene);

                foreach (var wo in List(p, "workshop"))
                    if (wo is Dictionary<string, object> w && Workshop.Decode(w) is LevelData design)
                        Workshop.Store(profile, design);

                foreach (var so2 in List(p, "pendingScores"))
                {
                    if (!(so2 is Dictionary<string, object> ps)) throw new SaveFormatException("pending score must be an object");
                    var score = new PendingScore
                    {
                        LevelId = Str(ps, "levelId", ""),
                        Version = (int)Long(ps, "version", 0),
                        Moves = (int)Long(ps, "moves", 0),
                        TimeMs = (int)Long(ps, "timeMs", 0),
                        Attempts = (int)Long(ps, "attempts", 0),
                    };
                    foreach (var mo in List(ps, "solution"))
                    {
                        if (!(mo is List<object> m) || m.Count != 3 || !(m[0] is long i) || !(m[1] is long k) || !(m[2] is long arg))
                            throw new SaveFormatException("move must be [piece, kind, arg]");
                        score.Solution.Add(new Move((int)i, (MoveKind)k, (int)arg));
                    }
                    profile.PendingScores.Add(score);
                }

                save.Profiles.Add(profile);
            }

            return save;
        }

        static long Long(Dictionary<string, object> o, string key, long fallback) =>
            o.TryGetValue(key, out var v) && v is long l ? l : fallback;

        static bool Bool(Dictionary<string, object> o, string key, bool fallback) =>
            o.TryGetValue(key, out var v) && v is bool b ? b : fallback;

        static string Str(Dictionary<string, object> o, string key, string fallback) =>
            o.TryGetValue(key, out var v) && v is string s ? s : fallback;

        static List<object> List(Dictionary<string, object> o, string key) =>
            o.TryGetValue(key, out var v) && v is List<object> l ? l : new List<object>();

        static T Enum<T>(Dictionary<string, object> o, string key) where T : struct =>
            o.TryGetValue(key, out var v) && v is string s && System.Enum.TryParse<T>(s, out var e) ? e : default;
    }

    /// <summary>
    /// Upgrades older save data in place, one schema step at a time. Schema 1 is the first, so there is nothing
    /// to do yet; a new schema adds a step here and bumps SaveData.CurrentSchemaVersion (docs/06 "Sürümleme").
    /// </summary>
    public static class SaveMigrations
    {
        public static void Migrate(Dictionary<string, object> data, int fromSchema)
        {
            int v = fromSchema;
            while (v < SaveData.CurrentSchemaVersion)
            {
                // Each step goes here, for example: if (v == 1) { /* rename a key */ v = 2; continue; }
                throw new SaveFormatException($"no migration from schema {v}");
            }
        }
    }
}
