using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    public class FrameBudgetTests
    {
        const int Fast = 16_667; // 60 fps
        const int Slow = 25_000; // 40 fps

        static int Feed(FrameBudget budget, int frameMicros, int seconds)
        {
            int changes = 0;
            for (long t = 0; t < seconds * 1_000_000L; t += frameMicros)
                if (budget.Sample(frameMicros)) changes++;
            return changes;
        }

        [Test]
        public void KeepsLevelAtTarget()
        {
            var budget = new FrameBudget(60, 2);
            Assert.AreEqual(0, Feed(budget, Fast, 60));
            Assert.AreEqual(2, budget.Level);
        }

        [Test]
        public void StepsDownWhenSlowAndStopsAtLowest()
        {
            var budget = new FrameBudget(60, 2);
            Feed(budget, Slow, 5);
            Assert.AreEqual(1, budget.Level);
            Feed(budget, Slow, 60);
            Assert.AreEqual(0, budget.Level);
        }

        [Test]
        public void NeverStepsBackUp()
        {
            var budget = new FrameBudget(60, 1);
            Feed(budget, Slow, 5);
            Assert.AreEqual(0, budget.Level);
            Feed(budget, Fast, 120);
            Assert.AreEqual(0, budget.Level);
        }

        [Test]
        public void IgnoresSpikesAndOneSlowWindow()
        {
            var budget = new FrameBudget(60, 2);
            for (int i = 0; i < 20; i++) budget.Sample(400_000);
            Feed(budget, Slow, 2);
            Feed(budget, Fast, 2);
            Feed(budget, Slow, 2);
            Feed(budget, Fast, 2);
            Assert.AreEqual(2, budget.Level);
        }
    }
}
