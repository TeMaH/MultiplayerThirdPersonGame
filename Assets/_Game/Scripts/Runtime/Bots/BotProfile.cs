namespace Game.Bots
{
    /// <summary>
    /// Behaviour a bot plays with. The numeric values are stored in BotSettings.asset: do not reorder.
    /// </summary>
    public enum BotProfile
    {
        /// <summary>Stands still and faces the nearest visible opponent.</summary>
        Idle = 0,

        /// <summary>Strafes left and right, jumps now and then, faces the nearest visible opponent.</summary>
        Strafe = 1,

        /// <summary>Runs around the level, avoids obstacles and jumps when stuck.</summary>
        Wander = 2,

        /// <summary>Searches for an opponent, aims, keeps distance and fires in bursts.</summary>
        Duel = 3
    }
}
