using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>Reads the level format described in docs/05-seviye-tasarimi.md.</summary>
    public static class LevelJson
    {
        public static LevelData Parse(string json)
        {
            object root;
            try
            {
                root = MiniJson.Parse(json);
            }
            catch (FormatException e)
            {
                throw new LevelFormatException("Invalid JSON: " + e.Message);
            }

            if (!(root is Dictionary<string, object> o)) throw new LevelFormatException("Level root must be an object");

            var level = new LevelData
            {
                Id = RequireString(o, "id", "level"),
            };
            string ctx = "Level " + level.Id;

            level.Version = OptionalInt(o, "version", ctx, 1);
            level.Island = OptionalInt(o, "island", ctx, 0);
            level.TitleKey = OptionalString(o, "titleKey", ctx);
            level.Par = OptionalInt(o, "par", ctx, -1);
            level.Slack = OptionalInt(o, "slack", ctx, -1);
            level.StoryTrigger = OptionalString(o, "storyTrigger", ctx);

            var size = RequireObject(o, "size", ctx);
            level.Width = RequireInt(size, "w", ctx + " size");
            level.Height = RequireInt(size, "h", ctx + " size");

            if (o.TryGetValue("mechanics", out var mech) && mech != null)
            {
                foreach (var m in AsList(mech, ctx + " mechanics"))
                    level.Mechanics.Add(m as string ?? throw new LevelFormatException(ctx + ": mechanics must be strings"));
            }

            var pieces = AsList(Require(o, "pieces", ctx), ctx + " pieces");
            for (int i = 0; i < pieces.Count; i++)
            {
                if (!(pieces[i] is Dictionary<string, object> p))
                    throw new LevelFormatException($"{ctx}: piece {i} must be an object");
                level.Pieces.Add(ParsePiece(p, $"{ctx} piece {i}"));
            }

            if (o.TryGetValue("spark", out var spark) && spark != null)
            {
                if (!(spark is Dictionary<string, object> so)) throw new LevelFormatException(ctx + ": spark must be an object");
                level.SparkX = RequireInt(so, "x", ctx + " spark");
                level.SparkY = RequireInt(so, "y", ctx + " spark");
            }

            if (o.TryGetValue("hints", out var hints) && hints != null)
            {
                foreach (var h in AsList(hints, ctx + " hints"))
                {
                    if (!(h is Dictionary<string, object> ho)) throw new LevelFormatException(ctx + ": hints must be objects");
                    level.Hints.Add(new LevelHint(RequireInt(ho, "pieceIndex", ctx + " hint"),
                        RequireInt(ho, "targetState", ctx + " hint")));
                }
            }

            return level;
        }

        static PieceData ParsePiece(Dictionary<string, object> p, string ctx)
        {
            var typeName = RequireString(p, "type", ctx);
            int x = RequireInt(p, "x", ctx), y = RequireInt(p, "y", ctx);

            switch (typeName)
            {
                case "source":
                {
                    var dirName = RequireString(p, "dir", ctx);
                    if (!DirExtensions.TryParse(dirName, out var dir)) throw new LevelFormatException($"{ctx}: bad dir '{dirName}'");
                    return PieceData.Source(x, y, dir, OptionalBool(p, "fixed", ctx, true),
                        OptionalIntensity(p, "intensity", ctx, Intensity.Bright), OptionalBool(p, "dimmable", ctx, false));
                }
                case "lamp":
                {
                    var colorName = OptionalString(p, "color", ctx) ?? "white";
                    if (!LightColors.TryParse(colorName, out var color)) throw new LevelFormatException($"{ctx}: bad color '{colorName}'");
                    return PieceData.Lamp(x, y, color, OptionalIntensity(p, "needs", ctx, Intensity.Dim));
                }
                case "gate":
                {
                    var colorName = OptionalString(p, "color", ctx) ?? "white";
                    if (!LightColors.TryParse(colorName, out var color)) throw new LevelFormatException($"{ctx}: bad color '{colorName}'");
                    int order = RequireInt(p, "order", ctx);
                    if (order < 1) throw new LevelFormatException($"{ctx}: gate order starts at 1");
                    return PieceData.Gate(x, y, order, color, OptionalIntensity(p, "needs", ctx, Intensity.Dim));
                }
                case "sisli":
                    return PieceData.Sisli(x, y);
                case "shade":
                    return PieceData.Shade(x, y);
                case "wall":
                    return PieceData.Wall(x, y);
                case "fog":
                    return PieceData.Fog(x, y);
                case "mirror":
                {
                    int state = OptionalInt(p, "state", ctx, 0);
                    if (state != 0 && state != 1) throw new LevelFormatException($"{ctx}: mirror state must be 0 or 1");
                    return PieceData.Mirror(x, y, state, OptionalBool(p, "fixed", ctx, false));
                }
                case "rotor":
                {
                    int state = OptionalInt(p, "state", ctx, 0);
                    if (state != 0 && state != 1) throw new LevelFormatException($"{ctx}: rotor state must be 0 or 1");
                    return PieceData.Rotor(x, y, state, OptionalBool(p, "running", ctx, true), OptionalBool(p, "fixed", ctx, false));
                }
                case "prism":
                {
                    var dirName = OptionalString(p, "dir", ctx) ?? "S";
                    if (!DirExtensions.TryParse(dirName, out var stem)) throw new LevelFormatException($"{ctx}: bad dir '{dirName}'");
                    return PieceData.Prism(x, y, stem, OptionalBool(p, "fixed", ctx, false));
                }
                case "glass":
                {
                    var colorName = RequireString(p, "color", ctx);
                    if (!LightColors.TryParse(colorName, out var color) || color == LightColor.White)
                        throw new LevelFormatException($"{ctx}: glass color must be red, yellow, blue, orange, green or purple");
                    return PieceData.Glass(x, y, color, OptionalBool(p, "fixed", ctx, false));
                }
                case "slot":
                    return PieceData.Slot(x, y);
                case "ice":
                {
                    var mirror = OptionalString(p, "mirror", ctx);
                    int state = mirror == null ? 2 : mirror == "/" ? 0 : mirror == "\\" ? 1 : -1;
                    if (state < 0) throw new LevelFormatException($"{ctx}: ice mirror must be \"/\" or \"\\\\\"");
                    return PieceData.Ice(x, y, state, OptionalBool(p, "fixed", ctx, false));
                }
                case "portal":
                    return PieceData.Portal(x, y, RequireString(p, "pair", ctx), OptionalBool(p, "fixed", ctx, true));
                case "timedLamp":
                {
                    var colorName = OptionalString(p, "color", ctx) ?? "white";
                    if (!LightColors.TryParse(colorName, out var color)) throw new LevelFormatException($"{ctx}: bad color '{colorName}'");
                    int period = RequireInt(p, "period", ctx);
                    var window = AsList(Require(p, "window", ctx), ctx + " window");
                    if (window.Count != 2) throw new LevelFormatException($"{ctx}: window must be [from, to]");
                    int from = ToInt(window[0], "window", ctx), to = ToInt(window[1], "window", ctx);
                    int phase = OptionalInt(p, "phase", ctx, 0);
                    if (period < 2 || from < 0 || to < from || to >= period || phase < 0 || phase >= period)
                        throw new LevelFormatException($"{ctx}: timed lamp needs period >= 2 and 0 <= from <= to < period, 0 <= phase < period");
                    return PieceData.TimedLamp(x, y, period, from, to, phase, color);
                }
                default:
                    throw new LevelFormatException($"{ctx}: unknown piece type '{typeName}'");
            }
        }

        static object Require(Dictionary<string, object> o, string key, string ctx) =>
            o.TryGetValue(key, out var v) && v != null ? v : throw new LevelFormatException($"{ctx}: missing '{key}'");

        static Dictionary<string, object> RequireObject(Dictionary<string, object> o, string key, string ctx) =>
            Require(o, key, ctx) as Dictionary<string, object> ?? throw new LevelFormatException($"{ctx}: '{key}' must be an object");

        static List<object> AsList(object v, string ctx) =>
            v as List<object> ?? throw new LevelFormatException($"{ctx}: must be an array");

        static string RequireString(Dictionary<string, object> o, string key, string ctx) =>
            Require(o, key, ctx) as string ?? throw new LevelFormatException($"{ctx}: '{key}' must be a string");

        static string OptionalString(Dictionary<string, object> o, string key, string ctx)
        {
            if (!o.TryGetValue(key, out var v) || v == null) return null;
            return v as string ?? throw new LevelFormatException($"{ctx}: '{key}' must be a string");
        }

        static int RequireInt(Dictionary<string, object> o, string key, string ctx) => ToInt(Require(o, key, ctx), key, ctx);

        static int OptionalInt(Dictionary<string, object> o, string key, string ctx, int fallback) =>
            o.TryGetValue(key, out var v) && v != null ? ToInt(v, key, ctx) : fallback;

        static Intensity OptionalIntensity(Dictionary<string, object> o, string key, string ctx, Intensity fallback)
        {
            var name = OptionalString(o, key, ctx);
            if (name == null) return fallback;
            return Intensities.TryParse(name, out var i) ? i : throw new LevelFormatException($"{ctx}: '{key}' must be bright, soft or dim");
        }

        static bool OptionalBool(Dictionary<string, object> o, string key, string ctx, bool fallback)
        {
            if (!o.TryGetValue(key, out var v) || v == null) return fallback;
            return v is bool b ? b : throw new LevelFormatException($"{ctx}: '{key}' must be true or false");
        }

        static int ToInt(object v, string key, string ctx)
        {
            if (v is long l && l >= int.MinValue && l <= int.MaxValue) return (int)l;
            throw new LevelFormatException($"{ctx}: '{key}' must be an integer");
        }
    }
}
