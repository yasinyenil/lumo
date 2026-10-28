using System;
using System.Collections.Generic;
using System.Text;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// String tables from Assets/Localization/Tables/*.txt: one entry per line, tab separated,
    /// <c>key, tr, en</c> or (dialogue) <c>key, speaker key, tr, en</c>. Lines starting with '#' are comments.
    /// Placeholders are named: <c>{moves}</c> (docs/10 and the localization skill).
    /// </summary>
    public sealed class LocTable
    {
        public const string Turkish = "tr";
        public const string English = "en";

        sealed class Entry
        {
            public string Speaker;
            public string Tr;
            public string En;
            public int Order;
        }

        readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();

        public string Language { get; set; } = Turkish;

        public IEnumerable<string> Keys => _entries.Keys;

        public static LocTable Parse(params string[] tables)
        {
            var loc = new LocTable();
            foreach (var text in tables) loc.Add(text);
            return loc;
        }

        public void Add(string text)
        {
            var lines = (text ?? "").Replace("\r\n", "\n").Split('\n');
            for (int n = 0; n < lines.Length; n++)
            {
                var line = lines[n];
                if (line.Length == 0 || line[0] == '#') continue;
                var cells = line.Split('\t');
                if (cells.Length != 3 && cells.Length != 4)
                    throw new FormatException($"line {n + 1}: expected 3 or 4 tab-separated cells, got {cells.Length}");
                var key = cells[0];
                if (_entries.ContainsKey(key)) throw new FormatException($"line {n + 1}: duplicate key {key}");
                _entries[key] = cells.Length == 3
                    ? new Entry { Tr = cells[1], En = cells[2], Order = _entries.Count }
                    : new Entry { Speaker = cells[1], Tr = cells[2], En = cells[3], Order = _entries.Count };
            }
        }

        public bool Has(string key) => key != null && _entries.ContainsKey(key);

        /// <summary>Both languages are filled in.</summary>
        public bool IsComplete(string key) =>
            _entries.TryGetValue(key, out var e) && !string.IsNullOrWhiteSpace(e.Tr) && !string.IsNullOrWhiteSpace(e.En);

        /// <summary>The text in the current language; a missing key shows itself in brackets so it is easy to spot.</summary>
        public string Get(string key)
        {
            if (key == null || !_entries.TryGetValue(key, out var e)) return "[" + key + "]";
            var text = Language == English ? e.En : e.Tr;
            return string.IsNullOrEmpty(text) ? "[" + key + "]" : text;
        }

        public string Get(string key, params (string name, object value)[] args)
        {
            var text = Get(key);
            if (args == null || args.Length == 0) return text;
            var sb = new StringBuilder(text);
            foreach (var (name, value) in args) sb.Replace("{" + name + "}", Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>Speaker key of a dialogue line, or null.</summary>
        public string SpeakerOf(string key) => key != null && _entries.TryGetValue(key, out var e) ? e.Speaker : null;

        /// <summary>Keys that start with <paramref name="prefix"/> + "_", in table order (scene lines).</summary>
        public List<string> KeysWithPrefix(string prefix)
        {
            var found = new List<(int order, string key)>();
            foreach (var kv in _entries)
                if (kv.Key.StartsWith(prefix + "_", StringComparison.Ordinal)) found.Add((kv.Value.Order, kv.Key));
            found.Sort((a, b) => a.order.CompareTo(b.order));
            var keys = new List<string>(found.Count);
            foreach (var f in found) keys.Add(f.key);
            return keys;
        }
    }
}
