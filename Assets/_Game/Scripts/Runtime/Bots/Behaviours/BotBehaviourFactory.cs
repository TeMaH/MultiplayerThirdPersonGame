namespace Game.Bots
{
    /// <summary>Creates the behaviour for a profile.</summary>
    public static class BotBehaviourFactory
    {
        #region Public Methods

        /// <summary>Returns a new behaviour instance for <paramref name="profile"/>.</summary>
        public static IBotBehaviour Create(BotProfile profile)
        {
            switch (profile)
            {
                case BotProfile.Idle: return new IdleBehaviour();
                case BotProfile.Strafe: return new StrafeBehaviour();
                case BotProfile.Wander: return new WanderBehaviour();
                default: return new WanderBehaviour(); // Duel is added in task 3.1
            }
        }

        #endregion
    }
}
