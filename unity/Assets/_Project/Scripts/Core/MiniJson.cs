using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Lumo.Core
{
    /// <summary>
    /// Small dependency-free JSON reader, so Core parses levels the same way in Unity, in the
    /// dotnet tools and in tests. Objects become Dictionary&lt;string, object&gt;, arrays List&lt;object&gt;,
    /// integers long, other numbers double.
    /// </summary>
    internal static class MiniJson
    {
        public static object Parse(string json)
        {
            var p = new Parser(json ?? throw new ArgumentNullException(nameof(json)));
            p.SkipWhitespace();
            var value = p.ParseValue();
            p.SkipWhitespace();
            if (!p.AtEnd) throw p.Error("unexpected trailing characters");
            return value;
        }

        sealed class Parser
        {
            readonly string _s;
            int _i;

            public Parser(string s) => _s = s;

            public bool AtEnd => _i >= _s.Length;

            public FormatException Error(string message)
            {
                int line = 1, col = 1;
                for (int k = 0; k < _i && k < _s.Length; k++)
                {
                    if (_s[k] == '\n') { line++; col = 1; }
                    else col++;
                }
                return new FormatException($"{message} at line {line}, column {col}");
            }

            public void SkipWhitespace()
            {
                while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
            }

            char Peek() => _i < _s.Length ? _s[_i] : '\0';

            void Expect(char c)
            {
                if (Peek() != c) throw Error($"expected '{c}'");
                _i++;
            }

            public object ParseValue()
            {
                switch (Peek())
                {
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case '"': return ParseString();
                    case 't': return ParseLiteral("true", true);
                    case 'f': return ParseLiteral("false", false);
                    case 'n': return ParseLiteral("null", null);
                    default: return ParseNumber();
                }
            }

            Dictionary<string, object> ParseObject()
            {
                var obj = new Dictionary<string, object>();
                Expect('{');
                SkipWhitespace();
                if (Peek() == '}') { _i++; return obj; }

                while (true)
                {
                    SkipWhitespace();
                    var key = ParseString();
                    SkipWhitespace();
                    Expect(':');
                    SkipWhitespace();
                    obj[key] = ParseValue();
                    SkipWhitespace();
                    if (Peek() == ',') { _i++; continue; }
                    Expect('}');
                    return obj;
                }
            }

            List<object> ParseArray()
            {
                var list = new List<object>();
                Expect('[');
                SkipWhitespace();
                if (Peek() == ']') { _i++; return list; }

                while (true)
                {
                    SkipWhitespace();
                    list.Add(ParseValue());
                    SkipWhitespace();
                    if (Peek() == ',') { _i++; continue; }
                    Expect(']');
                    return list;
                }
            }

            string ParseString()
            {
                Expect('"');
                var sb = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw Error("unterminated string");
                    char c = _s[_i++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }

                    if (AtEnd) throw Error("unterminated escape");
                    char e = _s[_i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (_i + 4 > _s.Length) throw Error("bad unicode escape");
                            sb.Append((char)int.Parse(_s.Substring(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            _i += 4;
                            break;
                        default: throw Error($"bad escape '\\{e}'");
                    }
                }
            }

            object ParseLiteral(string word, object value)
            {
                if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) throw Error("unexpected token");
                _i += word.Length;
                return value;
            }

            object ParseNumber()
            {
                int start = _i;
                if (Peek() == '-') _i++;
                while (_i < _s.Length && "0123456789.eE+-".IndexOf(_s[_i]) >= 0) _i++;
                if (_i == start) throw Error("unexpected character");

                var text = _s.Substring(start, _i - start);
                if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long l)) return l;
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return d;
                throw Error($"bad number '{text}'");
            }
        }
    }
}
