namespace Game.Bots
{
    /// <summary>
    /// Strafes left and right, jumps now and then, faces the nearest visible opponent.
    /// </summary>
    public sealed class StrafeBehaviour : IBotBehaviour
    {
        #region Fields & Properties

        private float m_Sign = 1f;
        private float m_NextSwitchTime = -1f;

        /// <inheritdoc />
        public string Name => "Strafe";

        /// <inheritdoc />
        public string DebugState { get; private set; } = "Strafe";

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public void Reset()
        {
            m_Sign = 1f;
            m_NextSwitchTime = -1f;
            DebugState = "Strafe";
        }

        /// <inheritdoc />
        public BotCommand Tick(BotContext context, BotSettings settings)
        {
            if (m_NextSwitchTime < 0f)
            {
                m_NextSwitchTime = context.Time + context.Range(settings.StrafeIntervalMin, settings.StrafeIntervalMax);
            }
            else if (context.Time >= m_NextSwitchTime)
            {
                m_Sign = -m_Sign;
                m_NextSwitchTime = context.Time + context.Range(settings.StrafeIntervalMin, settings.StrafeIntervalMax);
            }

            var command = default(BotCommand);
            if (context.TryGetNearestVisibleTarget(out BotTarget target))
            {
                command = BehaviourUtils.LookAt(context, target);
            }

            command.MoveDirection = BotMath.RightOf(context.CameraForward) * m_Sign;
            command.Jump = context.Random.NextDouble() < settings.JumpChancePerSecond * context.DeltaTime;
            DebugState = m_Sign > 0f ? "Strafe right" : "Strafe left";
            return command;
        }

        #endregion
    }
}
