using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Phase of the <see cref="DuelBehaviour"/>.
    /// </summary>
    public enum DuelState
    {
        /// <summary>No target: the bot wanders and looks for one.</summary>
        Search,

        /// <summary>The bot has a target: it aims, keeps its distance and fires in bursts.</summary>
        Engage
    }

    /// <summary>
    /// Searches for an opponent, aims, keeps its distance and fires in bursts.
    /// The weapon fires only while aiming and only on the press, so the fire command
    /// is given in bursts with pauses, and only after the aim has settled.
    /// </summary>
    public sealed class DuelBehaviour : IBotBehaviour
    {
        #region Fields & Properties

        private readonly WanderBehaviour m_Search = new WanderBehaviour();
        private ulong m_TargetId;
        private float m_CandidateSince = -1f;
        private float m_LastSeenTime;
        private Vector2 m_AimOffset;
        private float m_NextAimOffsetTime;
        private float m_StrafeSign = 1f;
        private float m_NextStrafeSwitchTime = -1f;
        private bool m_WasAiming;
        private float m_AimOnSince;
        private float m_BurstEndTime = -1f;
        private float m_PauseEndTime = -1f;

        /// <summary>Current phase.</summary>
        public DuelState State { get; private set; } = DuelState.Search;

        /// <inheritdoc />
        public string Name => "Duel";

        /// <inheritdoc />
        public string DebugState { get; private set; } = "Search";

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public void Reset()
        {
            State = DuelState.Search;
            DebugState = "Search";
            m_Search.Reset();
            m_TargetId = 0;
            m_CandidateSince = -1f;
            m_LastSeenTime = 0f;
            m_AimOffset = Vector2.zero;
            m_NextAimOffsetTime = 0f;
            m_StrafeSign = 1f;
            m_NextStrafeSwitchTime = -1f;
            m_WasAiming = false;
            m_AimOnSince = 0f;
            m_BurstEndTime = -1f;
            m_PauseEndTime = -1f;
        }

        /// <inheritdoc />
        public BotCommand Tick(BotContext context, BotSettings settings)
        {
            if (context.IsAiming && !m_WasAiming)
            {
                m_AimOnSince = context.Time;
            }

            m_WasAiming = context.IsAiming;

            BotTarget target;
            if (State == DuelState.Search)
            {
                if (context.TryGetNearestVisibleTarget(out target) && target.Distance <= settings.MaxEngageDistance)
                {
                    if (m_CandidateSince < 0f)
                    {
                        m_CandidateSince = context.Time;
                    }

                    if (context.Time - m_CandidateSince >= settings.ReactionTime)
                    {
                        State = DuelState.Engage;
                        m_TargetId = target.ClientId;
                        m_LastSeenTime = context.Time;
                        m_CandidateSince = -1f;
                    }
                }
                else
                {
                    m_CandidateSince = -1f;
                }

                if (State == DuelState.Search)
                {
                    return SearchCommand(context, settings);
                }
            }

            if (!context.TryGetTarget(m_TargetId, out target))
            {
                EnterSearch();
                return SearchCommand(context, settings);
            }

            if (target.IsVisible)
            {
                m_LastSeenTime = context.Time;
            }

            if (context.Time - m_LastSeenTime > settings.LoseTargetTime)
            {
                EnterSearch();
                return SearchCommand(context, settings);
            }

            // Aim error: a small random offset that changes now and then, so the bot sometimes misses.
            if (context.Time >= m_NextAimOffsetTime)
            {
                m_AimOffset = new Vector2(
                    context.Range(-settings.AimErrorDegrees, settings.AimErrorDegrees),
                    context.Range(-settings.AimErrorDegrees, settings.AimErrorDegrees));
                m_NextAimOffsetTime = context.Time + settings.AimErrorResampleInterval;
            }

            Vector3 toTarget = target.AimPoint - context.CameraPosition;
            Vector3 right = BotMath.RightOf(toTarget);
            Vector3 look = Quaternion.AngleAxis(m_AimOffset.x, Vector3.up) * (Quaternion.AngleAxis(-m_AimOffset.y, right) * toTarget);

            if (m_NextStrafeSwitchTime < 0f)
            {
                m_NextStrafeSwitchTime = context.Time + context.Range(settings.StrafeIntervalMin, settings.StrafeIntervalMax);
            }
            else if (context.Time >= m_NextStrafeSwitchTime)
            {
                m_StrafeSign = -m_StrafeSign;
                m_NextStrafeSwitchTime = context.Time + context.Range(settings.StrafeIntervalMin, settings.StrafeIntervalMax);
            }

            Vector3 flatToTarget = BotMath.Flatten(toTarget).normalized;
            Vector3 move = BotMath.RightOf(flatToTarget) * m_StrafeSign;
            if (target.Distance > settings.PreferredDistanceMax)
            {
                move += flatToTarget;
            }
            else if (target.Distance < settings.PreferredDistanceMin)
            {
                move -= flatToTarget;
            }

            move = move.normalized;

            // The error is measured to the real target point, not to the point with the offset:
            // the bot fires when the camera is close to the target, and the offset makes it miss.
            float aimError = Vector3.Angle(context.CameraForward, toTarget);
            bool canFire = target.IsVisible && context.IsAiming
                && context.Time - m_AimOnSince >= settings.AimSettleTime
                && aimError <= settings.FireAngleThreshold;
            if (canFire && context.Time >= m_PauseEndTime)
            {
                m_BurstEndTime = context.Time + settings.BurstDuration;
                m_PauseEndTime = m_BurstEndTime + settings.BurstPause;
            }

            bool wantFire = canFire && context.Time < m_BurstEndTime;

            DebugState = $"Engage {target.Name} {target.Distance:F1}m err {aimError:F1}°";
            return new BotCommand
            {
                MoveDirection = move,
                HasLookDirection = true,
                LookDirection = look,
                WantAim = true,
                WantFire = wantFire
            };
        }

        #endregion

        #region Private Methods

        private void EnterSearch()
        {
            State = DuelState.Search;
            m_CandidateSince = -1f;
            m_BurstEndTime = -1f;
            m_PauseEndTime = -1f;
            m_Search.Reset();
        }

        private BotCommand SearchCommand(BotContext context, BotSettings settings)
        {
            BotCommand command = m_Search.Tick(context, settings);
            command.WantAim = false;
            command.WantFire = false;
            DebugState = "Search: " + m_Search.DebugState;
            return command;
        }

        #endregion
    }
}
