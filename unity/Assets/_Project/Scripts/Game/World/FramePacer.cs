using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// Asks for 60 fps (Unity's mobile default is 30) and lets FrameBudget step the quality level down when the device
    /// cannot keep up (docs/06 "Performans bütçesi"). The decision is in Lumo.Game.Flow; this only feeds frame times
    /// and switches the level.
    /// </summary>
    public sealed class FramePacer : MonoBehaviour
    {
        public const int TargetFps = 60;

        FrameBudget _budget;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
            _budget = new FrameBudget(TargetFps, QualitySettings.GetQualityLevel());
        }

        void Update()
        {
            if (!_budget.Sample((int)(Time.unscaledDeltaTime * 1_000_000f))) return;
            QualitySettings.SetQualityLevel(_budget.Level, false);
            Debug.Log($"[Lumo] Frame budget missed; quality lowered to {QualitySettings.names[_budget.Level]}.");
        }
    }
}
