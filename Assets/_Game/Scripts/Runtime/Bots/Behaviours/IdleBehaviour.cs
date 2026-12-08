namespace Game.Bots
{
    /// <summary>
    /// Stands still and faces the nearest visible opponent.
    /// </summary>
    public sealed class IdleBehaviour : IBotBehaviour
    {
        #region Fields & Properties

        /// <inheritdoc />
        public string Name => "Idle";

        /// <inheritdoc />
        public string DebugState { get; private set; } = "Idle";

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public void Reset()
        {
            DebugState = "Idle";
        }

        /// <inheritdoc />
        public BotCommand Tick(BotContext context, BotSettings settings)
        {
            if (context.TryGetNearestVisibleTarget(out BotTarget target))
            {
                DebugState = $"Watching {target.Name} {target.Distance:F1}m";
                return BehaviourUtils.LookAt(context, target);
            }

            DebugState = "Idle";
            return default;
        }

        #endregion
    }
}
