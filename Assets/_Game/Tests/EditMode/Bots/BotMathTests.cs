using Game.Bots;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Tests for the pure direction and look math used by the bot.
    /// </summary>
    public class BotMathTests
    {
        private const float k_Tolerance = 1e-4f;

        [Test]
        public void WorldToMoveInput_Forward_IsForwardInput()
        {
            AssertVector(BotMath.WorldToMoveInput(Vector3.forward, Vector3.forward), 0f, 1f);
        }

        [Test]
        public void WorldToMoveInput_Right_IsRightInput()
        {
            AssertVector(BotMath.WorldToMoveInput(Vector3.right, Vector3.forward), 1f, 0f);
        }

        [Test]
        public void WorldToMoveInput_Back_IsBackwardInput()
        {
            AssertVector(BotMath.WorldToMoveInput(Vector3.back, Vector3.forward), 0f, -1f);
        }

        [Test]
        public void WorldToMoveInput_CameraTurnedRight_ForwardBecomesLeft()
        {
            AssertVector(BotMath.WorldToMoveInput(Vector3.forward, Vector3.right), -1f, 0f);
        }

        [Test]
        public void WorldToMoveInput_IgnoresVerticalPart()
        {
            AssertVector(BotMath.WorldToMoveInput(new Vector3(0f, 5f, 1f), Vector3.forward), 0f, 1f);
        }

        [Test]
        public void WorldToMoveInput_ZeroDirection_ReturnsZero()
        {
            AssertVector(BotMath.WorldToMoveInput(Vector3.zero, Vector3.forward), 0f, 0f);
        }

        [Test]
        public void WorldToMoveInput_CameraLookingUp_ReturnsZero()
        {
            AssertVector(BotMath.WorldToMoveInput(Vector3.forward, Vector3.up), 0f, 0f);
        }

        [Test]
        public void YawError_ForwardToRight_Is90()
        {
            Assert.That(BotMath.YawError(Vector3.forward, Vector3.right), Is.EqualTo(90f).Within(k_Tolerance));
        }

        [Test]
        public void YawError_ForwardToLeft_IsMinus90()
        {
            Assert.That(BotMath.YawError(Vector3.forward, Vector3.left), Is.EqualTo(-90f).Within(k_Tolerance));
        }

        [Test]
        public void YawError_IgnoresVerticalPart()
        {
            Assert.That(BotMath.YawError(Vector3.forward, new Vector3(1f, 1f, 0f)), Is.EqualTo(90f).Within(k_Tolerance));
        }

        [Test]
        public void PitchError_Up45_Is45()
        {
            Assert.That(BotMath.PitchError(Vector3.forward, new Vector3(0f, 1f, 1f)), Is.EqualTo(45f).Within(k_Tolerance));
        }

        [Test]
        public void PitchError_Down45_IsMinus45()
        {
            Assert.That(BotMath.PitchError(Vector3.forward, new Vector3(0f, -1f, 1f)), Is.EqualTo(-45f).Within(k_Tolerance));
        }

        [Test]
        public void LookDelta_AppliesGainAndClampsEachAxis()
        {
            AssertVector(BotMath.LookDelta(10f, -4f, 0.5f, 100f, 0.5f), 5f, -2f);
        }

        [Test]
        public void LookDelta_LargeYawIsClampedToMaxStep()
        {
            AssertVector(BotMath.LookDelta(90f, 0f, 0.5f, 6f, 0.5f), 6f, 0f);
        }

        [Test]
        public void LookDelta_LargeNegativeYawIsClampedToMinusMaxStep()
        {
            AssertVector(BotMath.LookDelta(-90f, 0f, 0.5f, 6f, 0.5f), -6f, 0f);
        }

        [Test]
        public void LookDelta_InsideDeadZone_ReturnsZero()
        {
            AssertVector(BotMath.LookDelta(0.3f, 0.3f, 0.5f, 100f, 0.5f), 0f, 0f);
        }

        [Test]
        public void RightOf_Forward_IsPositiveX()
        {
            AssertVector(BotMath.RightOf(Vector3.forward), 1f, 0f, 0f);
        }

        private static void AssertVector(Vector2 actual, float x, float y)
        {
            Assert.That(actual.x, Is.EqualTo(x).Within(k_Tolerance), "x");
            Assert.That(actual.y, Is.EqualTo(y).Within(k_Tolerance), "y");
        }

        private static void AssertVector(Vector3 actual, float x, float y, float z)
        {
            Assert.That(actual.x, Is.EqualTo(x).Within(k_Tolerance), "x");
            Assert.That(actual.y, Is.EqualTo(y).Within(k_Tolerance), "y");
            Assert.That(actual.z, Is.EqualTo(z).Within(k_Tolerance), "z");
        }
    }
}
