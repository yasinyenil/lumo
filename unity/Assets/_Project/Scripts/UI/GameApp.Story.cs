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
    /// <summary>GameApp, part: Story scenes.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Story scenes

        /// <summary>Plays a scene once per profile, then continues; with nothing to play, continues at once.</summary>
        void PlayScene(string scene, Action then)
        {
            var lines = StoryCatalog.Unseen(_loc, Profile, scene);
            if (lines.Count == 0)
            {
                then();
                return;
            }

            var queue = new DialogueQueue(scene, lines);
            var layer = Ui.Solid("screen", "dialogue-layer");

            var panel = Ui.Solid("card", "dialogue");
            var portraitSlot = Ui.Box();
            panel.Add(portraitSlot);
            var col = Ui.Box("col", "grow");
            var speaker = Ui.Text("", "dialogue__name");
            var text = Ui.Text("", "dialogue__text");
            col.Add(speaker);
            col.Add(text);
            panel.Add(col);
            var next = new Icon(IconKind.Next, Palette.Accent);
            next.AddToClassList("dialogue__next");
            panel.Add(next);
            layer.Add(panel);

            var skip = Ui.Button(T("UI_COMMON_SKIP"), null, IconKind.Skip, "skip", "btn--paper");
            layer.Add(skip);

            void Finish()
            {
                Profile.SeenScenes.Add(scene);
                Persist();
                CloseOverlay();
                then();
            }

            void Show()
            {
                var who = _loc.SpeakerOf(queue.Current);
                speaker.text = T(who);
                text.text = T(queue.Current);
                portraitSlot.Clear();
                portraitSlot.Add(Portrait.For(who, T(who)));
            }

            skip.clicked += Finish;
            layer.RegisterCallback<ClickEvent>(evt =>
            {
                if (skip.Contains(evt.target as VisualElement)) return;
                if (queue.Next()) Show();
                else Finish();
            });
            Overlay(layer);
            Show();
        }
    }
}
