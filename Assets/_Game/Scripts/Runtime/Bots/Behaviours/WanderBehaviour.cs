using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Runs around the level, avoids obstacles and jumps when stuck.
    /// </summary>
    public sealed class WanderBehaviour : IBotBehaviour
    {
        #region Fields & Properties

        private Vector3 m_Heading;
        private float m_NextTurnTime = -1f;

        /// <inheritdoc />
        public string Name => "Wander";

        /// <inheritdoc />
        public string DebugState { get; private set; } = "Wander";

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public void Reset()
        {
            m_Heading = Vector3.zero;
            m_NextTurnTime = -1f;
            DebugState = "Wander";
        }

        /// <inheritdoc />
        public BotCommand Tick(BotContext context, BotSettings settings)
        {
            if (m_Heading == Vector3.zero)
            {
                m_Heading = BotMath.Flatten(context.CameraForward).normalized;
                if (m_Heading == Vector3.zero)
                {
                    m_Heading = Vector3.forward;
                }

                m_NextTurnTime = context.Time + context.Range(settings.WanderTurnIntervalMin, settings.WanderTurnIntervalMax);
            }

            bool jump = false;
            if (context.IsStuck)
            {
                jump = true;
                Turn(context, 90f, 180f);
                DebugState = "Stuck, jumping";
                m_NextTurnTime = context.Time + context.Range(settings.WanderTurnIntervalMin, settings.WanderTurnIntervalMax);
            }
            else if (context.ObstacleAhead)
            {
                Turn(context, 90f, 180f);
                DebugState = "Avoiding obstacle";
                m_NextTurnTime = context.Time + context.Range(settings.WanderTurnIntervalMin, settings.WanderTurnIntervalMax);
            }
            else if (context.Time >= m_NextTurnTime)
            {
                Turn(context, 30f, 120f);
                DebugState = "Wandering";
                m_NextTurnTime = context.Time + context.Range(settings.WanderTurnIntervalMin, settings.WanderTurnIntervalMax);
            }
            else
            {
                DebugState = "Wandering";
            }

            return new BotCommand
            {
                MoveDirection = m_Heading,
                Jump = jump,
                HasLookDirection = true,
                LookDirection = m_Heading
            };
        }

        #endregion

        #region Private Methods

        private void Turn(BotContext context, float minDegrees, float maxDegrees)
        {
            float angle = context.Range(minDegrees, maxDegrees) * (context.Random.NextDouble() < 0.5 ? -1f : 1f);
            m_Heading = Quaternion.AngleAxis(angle, Vector3.up) * m_Heading;
        }

        #endregion
    }
}
