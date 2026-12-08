using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// What the bot wants to do this frame. <see cref="BotInput"/> turns it into input events.
    /// </summary>
    public struct BotCommand
    {
        /// <summary>World direction to move in. Zero means stand still.</summary>
        public Vector3 MoveDirection;

        /// <summary>Hold sprint.</summary>
        public bool Sprint;

        /// <summary>Start a jump this frame.</summary>
        public bool Jump;

        /// <summary>True if <see cref="LookDirection"/> should be used.</summary>
        public bool HasLookDirection;

        /// <summary>World direction the camera should face.</summary>
        public Vector3 LookDirection;

        /// <summary>Aiming should be on.</summary>
        public bool WantAim;

        /// <summary>The fire button should be held.</summary>
        public bool WantFire;

        /// <summary>Returns a command that makes the camera face <paramref name="direction"/>.</summary>
        public static BotCommand LookAt(Vector3 direction)
        {
            return new BotCommand { HasLookDirection = direction.sqrMagnitude > 1e-6f, LookDirection = direction };
        }
    }
}
