using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    public class CosmeticsLocTests
    {
        [Test]
        public void EveryCostumeAndShoreItemHasAName()
        {
            // These keys are built from ids at runtime, so the "keys the code uses" test cannot see them.
            var loc = Repo.Loc();
            foreach (var c in Wardrobe.All) Assert.IsTrue(loc.Has(c.NameKey), c.NameKey);
            foreach (var i in Shore.All) Assert.IsTrue(loc.Has(i.NameKey), i.NameKey);
        }

        [Test]
        public void EveryAchievementHasANameAndAGoal()
        {
            var loc = Repo.Loc();
            foreach (var a in Achievements.All)
            {
                Assert.IsTrue(loc.Has(a.NameKey), a.NameKey);
                Assert.IsTrue(loc.Has(a.DescriptionKey), a.DescriptionKey);
            }
        }
    }
}
