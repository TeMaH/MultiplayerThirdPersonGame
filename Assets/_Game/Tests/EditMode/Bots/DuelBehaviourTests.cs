using Game.Bots;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Tests for the Duel behaviour: reaction time, aiming, bursts, and losing the target.
    /// Time values rely on the default BotSettings: ReactionTime 0.25, AimSettleTime 0.2,
    /// BurstDuration 0.6, BurstPause 0.35, LoseTargetTime 2.
    /// </summary>
    public class DuelBehaviourTests
    {
        private BotSettings m_Settings;
        private BotContext m_Context;
        private DuelBehaviour m_Behaviour;

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<BotSettings>();
            m_Context = new BotContext
            {
                DeltaTime = 0.02f,
                CameraPosition = new Vector3(0f, 1.2f, 0f),
                CameraForward = Vector3.forward,
                CanShoot = true,
                Random = new System.Random(1)
            };
            m_Behaviour = new DuelBehaviour();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Settings);
        }

        [Test]
        public void NoTargets_SearchesWithoutAiming()
        {
            BotCommand command = Tick(0f);

            Assert.That(m_Behaviour.State, Is.EqualTo(DuelState.Search));
            Assert.That(command.WantAim, Is.False);
            Assert.That(command.WantFire, Is.False);
        }

        [Test]
        public void VisibleTarget_EngagesAfterReactionTime()
        {
            AddTarget();

            Tick(0f);
            Assert.That(m_Behaviour.State, Is.EqualTo(DuelState.Search));

            BotCommand command = Tick(0.3f);
            Assert.That(m_Behaviour.State, Is.EqualTo(DuelState.Engage));
            Assert.That(command.WantAim, Is.True);
        }

        [Test]
        public void Engaged_AimedAndSettled_Fires()
        {
            AddTarget();
            Engage(true);

            Assert.That(Tick(0.6f).WantFire, Is.True);
        }

        [Test]
        public void Engaged_NotAiming_DoesNotFire()
        {
            AddTarget();
            Engage(false);

            BotCommand command = Tick(0.6f);

            Assert.That(command.WantFire, Is.False);
            Assert.That(command.WantAim, Is.True);
        }

        [Test]
        public void Engaged_AimOff30Degrees_DoesNotFire()
        {
            AddTarget();
            Engage(true);
            m_Context.CameraForward = Quaternion.Euler(0f, 30f, 0f) * Vector3.forward;

            Assert.That(Tick(0.6f).WantFire, Is.False);
        }

        [Test]
        public void Engaged_BurstThenPause()
        {
            AddTarget();
            Engage(true);

            Assert.That(Tick(0.6f).WantFire, Is.True, "burst at t=0.6");
            Assert.That(Tick(1.3f).WantFire, Is.False, "pause until 1.55");
            Assert.That(Tick(1.6f).WantFire, Is.True, "next burst at t=1.6");
        }

        [Test]
        public void TargetHidden_LosesItAfterLoseTime()
        {
            AddTarget();
            Engage(true);

            m_Context.Targets.Clear();
            AddTarget(false);

            Tick(1.0f);
            Assert.That(m_Behaviour.State, Is.EqualTo(DuelState.Engage));

            Tick(2.5f);
            Assert.That(m_Behaviour.State, Is.EqualTo(DuelState.Search));
        }

        [Test]
        public void TargetGone_ReturnsToSearch()
        {
            AddTarget();
            Engage(true);

            m_Context.Targets.Clear();
            BotCommand command = Tick(0.4f);

            Assert.That(m_Behaviour.State, Is.EqualTo(DuelState.Search));
            Assert.That(command.WantFire, Is.False);
        }

        [Test]
        public void Factory_CreatesDuel()
        {
            Assert.That(BotBehaviourFactory.Create(BotProfile.Duel), Is.InstanceOf<DuelBehaviour>());
        }

        private BotCommand Tick(float time)
        {
            m_Context.Time = time;
            return m_Behaviour.Tick(m_Context, m_Settings);
        }

        private void AddTarget(bool visible = true)
        {
            m_Context.Targets.Add(new BotTarget
            {
                ClientId = 7,
                Name = "Host",
                AimPoint = new Vector3(0f, 1.2f, 10f),
                Distance = 10f,
                IsVisible = visible
            });
        }

        /// <summary>Ticks at t=0 and t=0.3: the bot sees the target and engages. Aiming is on from t=0.3 if requested.</summary>
        private void Engage(bool aimingFromSecondTick)
        {
            m_Context.IsAiming = false;
            Tick(0f);
            m_Context.IsAiming = aimingFromSecondTick;
            Tick(0.3f);
        }
    }
}
