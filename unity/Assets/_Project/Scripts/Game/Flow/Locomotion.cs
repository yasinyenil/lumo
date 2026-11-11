using System;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// The numbers behind walking and the lantern (docs/v3/01 "Kamera ve kontroller"), engine free so they are tested
    /// with dotnet. Running has no button: pushing the stick past <see cref="RunThreshold"/> runs.
    /// </summary>
    public static class Locomotion
    {
        public const float WalkSpeed = 3f;
        public const float RunSpeed = 5.5f;
        public const float RunThreshold = 0.8f;
        public const float DeadZone = 0.15f;
        /// <summary>Seconds from standing to full speed.</summary>
        public const float AccelTime = 0.15f;

        public static bool IsRunning(float stick) => stick >= RunThreshold;

        /// <summary>Speed in m/s for a stick push of 0..1: still inside the dead zone, walking up to the threshold, then running.</summary>
        public static float TargetSpeed(float stick)
        {
            if (stick < DeadZone) return 0f;
            if (stick >= RunThreshold) return RunSpeed;
            return WalkSpeed * (stick - DeadZone) / (RunThreshold - DeadZone) * 0.6f + WalkSpeed * 0.4f;
        }

        /// <summary>Moves <paramref name="current"/> towards <paramref name="target"/> at the acceleration that reaches run speed in <see cref="AccelTime"/>.</summary>
        public static float Approach(float current, float target, float dt)
        {
            float step = RunSpeed / AccelTime * dt;
            return Math.Abs(target - current) <= step ? target : current + Math.Sign(target - current) * step;
        }

        /// <summary>The lantern locks to 45° steps so it is readable and easy to aim with a thumb. Degrees in, degrees (0..315) out.</summary>
        public static int SnapAim(float degrees)
        {
            int step = (int)Math.Round(degrees / 45.0, MidpointRounding.AwayFromZero);
            return ((step % 8) + 8) % 8 * 45;
        }

        /// <summary>Is a point at <paramref name="distance"/> and <paramref name="angleOff"/> degrees off the aim inside the light cone?</summary>
        public static bool InCone(float distance, float angleOff, float range, float halfAngle)
            => distance <= range && Math.Abs(angleOff) <= halfAngle;
    }
}
