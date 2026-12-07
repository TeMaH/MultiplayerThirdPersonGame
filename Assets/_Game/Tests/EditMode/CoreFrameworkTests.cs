using Blocks.Gameplay.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Smoke tests over pure-logic types from the template's Core assembly.
    /// They show that this test assembly compiles against the Blocks assemblies
    /// and runs in the Test Runner; add tests for the Game assembly next to them.
    /// </summary>
    public class CoreFrameworkTests
    {
        [TestCase(Interpolator.CurveType.Linear)]
        [TestCase(Interpolator.CurveType.SmoothDeparture)]
        [TestCase(Interpolator.CurveType.SmoothStep)]
        public void Curve_StartsAtZero_EndsAtOne(Interpolator.CurveType curve)
        {
            var interpolator = new Interpolator();

            Assert.That(interpolator.GetNormalizedCurveValue(curve, 0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(interpolator.GetNormalizedCurveValue(curve, 1f), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void MoveTo_WithZeroDuration_JumpsToTarget()
        {
            var interpolator = new Interpolator(2f, Interpolator.CurveType.Linear);

            interpolator.MoveTo(5f, 0f);

            Assert.That(interpolator.GetValue(), Is.EqualTo(5f));
            Assert.That(interpolator.IsMoving(), Is.False);
        }

        [Test]
        public void RuntimeStat_Equals_ToleratesFloatRounding()
        {
            var stat = new RuntimeStat
            {
                StatHash = 42,
                CurrentValue = 0.3f,
                SourcePlayerId = 7,
                SourceType = ModificationSource.Damage
            };
            var almostSame = stat;
            almostSame.CurrentValue = 0.3f + 1e-7f;
            var otherSource = stat;
            otherSource.SourceType = ModificationSource.Healing;

            Assume.That(almostSame.CurrentValue, Is.Not.EqualTo(stat.CurrentValue));
            Assert.That(stat.Equals(almostSame), Is.True);
            Assert.That(stat.Equals(otherSource), Is.False);
        }
    }
}
