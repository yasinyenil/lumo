using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Lumo.Core;
using Lumo.Game.Flow;
using Lumo.Game.Fx;
using Lumo.Game.World;
using Lumo.Services;
using Lumo.Services.Offline;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using PlayMode = Lumo.Core.PlayMode;

namespace Lumo.UI
{
    /// <summary>GameApp, part: Günlük Işık.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Günlük Işık (docs/04 "Günlük Bulmaca"): one puzzle a day, made on the device, offline.

        Task<LevelData> _daily;
        DateTime _dailyFor;

        /// <summary>Today's puzzle; the generator runs off the main thread once per day.</summary>
        Task<LevelData> DailyLevel()
        {
            var today = DateTime.Today;
            if (_daily == null || _dailyFor != today || _daily.IsFaulted)
            {
                _dailyFor = today;
                _daily = Task.Run(() => DailyPuzzle.Generate(today));
            }
            return _daily;
        }

        /// <summary>"30 Ekim" / "October 30".</summary>
        string DailyDate(DateTime day) => _loc.Get("UI_DAILY_DATE", ("day", day.Day), ("month", T($"UI_MONTH_{day.Month}")));

        void OpenDaily()
        {
            var today = DateTime.Today;
            var (_, card) = OpenModal("sheet");
            card.AddToClassList("daily-card");
            card.Add(Ui.Text(T("UI_DAILY_TITLE"), "t-title", "t-accent", "t-center"));
            card.Add(Ui.Text(_loc.Get("UI_DAILY_SUBTITLE", ("date", DailyDate(today)), ("level", T($"UI_DAILY_LEVEL_{DailyPuzzle.Difficulty(today)}"))), "t-body", "t-center"));

            // The last seven days: filled where solved, today ringed.
            var week = Ui.Box("daily-week");
            var days = DailyProgress.Week(Profile, today);
            for (int i = 0; i < days.Length; i++)
            {
                var dot = Ui.Box("daily-day");
                if (days[i]) dot.AddToClassList("daily-day--done");
                if (i == days.Length - 1) dot.AddToClassList("daily-day--today");
                if (days[i]) dot.Add(new Icon(IconKind.Check, Palette.White));
                week.Add(dot);
            }
            card.Add(week);

            int streak = DailyProgress.Streak(Profile, today);
            card.Add(Ui.Text(streak > 0 ? _loc.Get("UI_DAILY_STREAK", ("days", streak)) : T("UI_DAILY_STREAK_NONE"), "t-heading", "t-center"));

            bool done = Profile.Dailies.TryGetValue(DailyPuzzle.Key(today), out var record);
            if (done)
            {
                card.Add(Ui.Text(T("UI_DAILY_DONE"), "t-small", "t-center"));
                if (Profile.Mode != PlayMode.Explore)
                    card.Add(new StarsView(record.Stars, 40f) { style = { alignSelf = Align.Center, marginTop = 10f } });
            }

            var row = Ui.Box("row");
            row.style.marginTop = 24f;
            row.style.justifyContent = Justify.Center;
            row.Add(Ui.Button(T("UI_COMMON_CLOSE"), CloseOverlay));
            row.Add(Ui.Button(T(done ? "UI_DAILY_REPLAY" : "UI_DAILY_PLAY"), PlayDaily, IconKind.Play, "btn--primary", "btn--big"));
            card.Add(row);
        }

        async void PlayDaily()
        {
            LevelData level;
            try
            {
                level = await DailyLevel();
            }
            catch (Exception e)
            {
                // Never a stuck screen (CLAUDE.md rule 3): say so and stay on the map.
                Debug.LogException(e);
                Toast(T("UI_DAILY_ERROR"));
                return;
            }
            if (_view != View.Map) return;
            CloseOverlay();
            StartLevel(level);
        }
    }
}
