using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    public class LocomotionTests
    {
        [Test]
        public void StickPushPicksStandWalkOrRun()
        {
            Assert.AreEqual(0f, Locomotion.TargetSpeed(0.1f), "dead zone");
            Assert.Greater(Locomotion.TargetSpeed(0.2f), 1f, "a small push already walks at a useful pace");
            Assert.AreEqual(Locomotion.WalkSpeed, Locomotion.TargetSpeed(0.799f), 0.05f);
            Assert.AreEqual(Locomotion.RunSpeed, Locomotion.TargetSpeed(0.8f));
            Assert.AreEqual(Locomotion.RunSpeed, Locomotion.TargetSpeed(1f));
            Assert.IsFalse(Locomotion.IsRunning(0.79f));
            Assert.IsTrue(Locomotion.IsRunning(0.8f));
        }

        [Test]
        public void WalkSpeedGrowsWithThePush()
        {
            float last = 0f;
            for (float s = Locomotion.DeadZone; s < Locomotion.RunThreshold; s += 0.05f)
            {
                float v = Locomotion.TargetSpeed(s);
                Assert.Greater(v, last);
                Assert.LessOrEqual(v, Locomotion.WalkSpeed + 0.001f);
                last = v;
            }
        }

        [Test]
        public void ReachesRunSpeedInTheAccelTimeAndNeverOvershoots()
        {
            float v = 0f, t = 0f;
            while (v < Locomotion.RunSpeed && t < 1f)
            {
                v = Locomotion.Approach(v, Locomotion.RunSpeed, 1f / 60f);
                t += 1f / 60f;
            }
            Assert.AreEqual(Locomotion.AccelTime, t, 0.03f);
            Assert.AreEqual(Locomotion.RunSpeed, Locomotion.Approach(v, Locomotion.RunSpeed, 1f));
            Assert.AreEqual(0f, Locomotion.Approach(0.01f, 0f, 1f / 60f), "stops exactly");
        }

        [Test]
        public void AimSnapsToEighths()
        {
            Assert.AreEqual(0, Locomotion.SnapAim(10f));
            Assert.AreEqual(45, Locomotion.SnapAim(30f));
            Assert.AreEqual(90, Locomotion.SnapAim(100f));
            Assert.AreEqual(315, Locomotion.SnapAim(-40f));
            Assert.AreEqual(0, Locomotion.SnapAim(350f));
            Assert.AreEqual(180, Locomotion.SnapAim(-180f));
        }

        [Test]
        public void ConeNeedsRangeAndAngle()
        {
            Assert.IsTrue(Locomotion.InCone(5f, 20f, 7f, 25f));
            Assert.IsTrue(Locomotion.InCone(5f, -25f, 7f, 25f));
            Assert.IsFalse(Locomotion.InCone(7.1f, 0f, 7f, 25f));
            Assert.IsFalse(Locomotion.InCone(2f, 26f, 7f, 25f));
        }
    }
}
