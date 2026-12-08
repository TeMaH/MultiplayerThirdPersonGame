using Game.Bots;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Tests for the Idle, Strafe and Wander behaviours and the behaviour factory.
    /// </summary>
    public class BotBehaviourTests
    {
        private const float k_Tolerance = 1e-3f;

        private BotSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<BotSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Settings);
        }

        [TestCase(BotProfile.Idle)]
        [TestCase(BotProfile.Strafe)]
        [TestCase(BotProfile.Wander)]
        public void Factory_CreatesBehaviourWithProfileName(BotProfile profile)
        {
            Assert.That(BotBehaviourFactory.Create(profile).Name, Is.EqualTo(profile.ToString()));
        }

        [Test]
        public void Idle_NoTargets_DoesNothing()
        {
            var behaviour = new IdleBehaviour();
            var context = CreateContext(0f);

            BotCommand command = behaviour.Tick(context, m_Settings);

            Assert.That(command.MoveDirection, Is.EqualTo(Vector3.zero));
            Assert.That(command.HasLookDirection, Is.False);
            Assert.That(command.WantFire, Is.False);
        }

        [Test]
        public void Idle_VisibleTarget_LooksAtIt()
        {
            var behaviour = new IdleBehaviour();
            var context = CreateContext(0f);
            context.CameraPosition = new Vector3(0f, 1.2f, 0f);
            context.Targets.Add(new BotTarget
            {
                ClientId = 2,
                Name = "Enemy",
                AimPoint = new Vector3(5f, 1.2f, 0f),
                Distance = 5f,
                IsVisible = true
            });

            BotCommand command = behaviour.Tick(context, m_Settings);

            Assert.That(command.HasLookDirection, Is.True);
            Assert.That(command.LookDirection.normalized.x, Is.EqualTo(1f).Within(k_Tolerance));
            Assert.That(command.LookDirection.normalized.z, Is.EqualTo(0f).Within(k_Tolerance));
        }

        [Test]
        public void Strafe_MovesSideways()
        {
            var behaviour = new StrafeBehaviour();
            var context = CreateContext(0f);

            BotCommand command = behaviour.Tick(context, m_Settings);

            Assert.That(Mathf.Abs(Vector3.Dot(command.MoveDirection, Vector3.forward)), Is.LessThan(k_Tolerance));
            Assert.That(command.MoveDirection.magnitude, Is.EqualTo(1f).Within(k_Tolerance));
        }

        [Test]
        public void Strafe_SwitchesSideAfterInterval()
        {
            var behaviour = new StrafeBehaviour();
            var context = CreateContext(0f);

            float firstSign = Mathf.Sign(behaviour.Tick(context, m_Settings).MoveDirection.x);
            context.Time = 2.1f;
            float secondSign = Mathf.Sign(behaviour.Tick(context, m_Settings).MoveDirection.x);

            Assert.That(secondSign, Is.EqualTo(-firstSign));
        }

        [Test]
        public void Wander_ObstacleAhead_TurnsAtLeast90Degrees()
        {
            var behaviour = new WanderBehaviour();
            var context = CreateContext(0f);
            Vector3 h0 = behaviour.Tick(context, m_Settings).MoveDirection;

            context.ObstacleAhead = true;
            context.Time = 0.1f;
            Vector3 h1 = behaviour.Tick(context, m_Settings).MoveDirection;

            Assert.That(Vector3.Dot(h0.normalized, h1.normalized), Is.LessThanOrEqualTo(0.01f));
        }

        [Test]
        public void Wander_Stuck_Jumps()
        {
            var behaviour = new WanderBehaviour();
            var context = CreateContext(0f);
            behaviour.Tick(context, m_Settings);

            context.IsStuck = true;
            context.Time = 0.1f;
            BotCommand command = behaviour.Tick(context, m_Settings);

            Assert.That(command.Jump, Is.True);
        }

        private static BotContext CreateContext(float time)
        {
            return new BotContext
            {
                Time = time,
                DeltaTime = 0.02f,
                CameraForward = Vector3.forward,
                Random = new System.Random(1)
            };
        }
    }
}
