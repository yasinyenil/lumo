using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    /// <summary>Tap-to-walk steering (docs/v3/01): corners in order, run far and walk near, stop when blocked.</summary>
    public class PathFollowerTests
    {
        /// <summary>Walks the follower like the motor would; returns the seconds it took, or -1 if it never ended.</summary>
        static float Walk(PathFollower follower, ref float x, ref float z, bool blocked = false)
        {
            const float dt = 0.02f;
            for (int i = 0; i < 5000; i++)
            {
                if (!follower.Step(x, z, dt, out float dx, out float dz, out float push)) return i * dt;
                Assert.AreEqual(1f, dx * dx + dz * dz, 0.001f, "direction is a unit vector");
                if (blocked) continue;
                float speed = Locomotion.TargetSpeed(push);
                x += dx * speed * dt;
                z += dz * speed * dt;
            }
            return -1f;
        }

        [Test]
        public void FollowsCornersToTheEnd()
        {
            var follower = new PathFollower();
            follower.Start(new[] { 0f, 0f, 5f, 0f, 5f, 5f }, 0.2f);
            float x = 0f, z = 0f;
            Assert.Greater(Walk(follower, ref x, ref z), 0f);
            Assert.IsTrue(follower.Arrived);
            Assert.AreEqual(5f, x, 0.4f);
            Assert.AreEqual(5f, z, 0.25f);
        }

        [Test]
        public void RunsWhenFarAndWalksWhenNear()
        {
            var follower = new PathFollower();
            follower.Start(new[] { 20f, 0f }, 0.2f);
            Assert.IsTrue(follower.Step(0f, 0f, 0.02f, out _, out _, out float far));
            Assert.IsTrue(Locomotion.IsRunning(far));
            Assert.IsTrue(follower.Step(18f, 0f, 0.02f, out _, out _, out float near));
            Assert.IsFalse(Locomotion.IsRunning(near));
            Assert.Greater(Locomotion.TargetSpeed(near), 0f);
        }

        [Test]
        public void StopsShortOfAThing()
        {
            var follower = new PathFollower();
            follower.Start(new[] { 10f, 0f }, 1.7f);
            float x = 0f, z = 0f;
            Walk(follower, ref x, ref z);
            Assert.IsTrue(follower.Arrived);
            Assert.That(x, Is.InRange(8f, 8.4f));
        }

        [Test]
        public void GivesUpWhenNothingMoves()
        {
            var follower = new PathFollower();
            follower.Start(new[] { 10f, 0f }, 0.2f);
            float x = 0f, z = 0f;
            float seconds = Walk(follower, ref x, ref z, blocked: true);
            Assert.That(seconds, Is.InRange(PathFollower.StuckSeconds - 0.1f, PathFollower.StuckSeconds + 0.1f));
            Assert.IsFalse(follower.Arrived);
            Assert.IsFalse(follower.Active);
        }

        [Test]
        public void AlreadyThereIsArrived()
        {
            var follower = new PathFollower();
            follower.Start(new[] { 1f, 1f }, 0.5f);
            Assert.IsFalse(follower.Step(1.1f, 1f, 0.02f, out _, out _, out _));
            Assert.IsTrue(follower.Arrived);
            follower.Start(new float[0], 0.5f);
            Assert.IsFalse(follower.Active);
        }
    }
}
