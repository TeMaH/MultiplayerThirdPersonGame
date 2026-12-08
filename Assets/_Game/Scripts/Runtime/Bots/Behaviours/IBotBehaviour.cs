namespace Game.Bots
{
    /// <summary>
    /// One bot profile. Called once per frame while the bot's player is alive.
    /// </summary>
    public interface IBotBehaviour
    {
        /// <summary>Profile name for logs and the overlay.</summary>
        string Name { get; }

        /// <summary>Short state text for the overlay.</summary>
        string DebugState { get; }

        /// <summary>Forgets all state. Called on spawn and respawn.</summary>
        void Reset();

        /// <summary>Decides what to do this frame.</summary>
        BotCommand Tick(BotContext context, BotSettings settings);
    }

    /// <summary>
    /// Helpers shared by the behaviours.
    /// </summary>
    internal static class BehaviourUtils
    {
        /// <summary>Returns a command that makes the camera face the target's aim point.</summary>
        public static BotCommand LookAt(BotContext context, BotTarget target)
        {
            return BotCommand.LookAt(target.AimPoint - context.CameraPosition);
        }
    }
}
