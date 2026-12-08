using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Turns a <see cref="BotCommand"/> into the same input events the template's input handlers raise.
    /// </summary>
    public sealed class BotInput
    {
        #region Fields & Properties

        private readonly BotSettings m_Settings;
        private bool m_FireHeld;
        private bool m_SprintHeld;
        private float m_JumpReleaseTime = -1f;
        private float m_NextAimToggleTime;

        /// <summary>The flat world direction of the last move command. Zero after <see cref="ReleaseAll"/>.</summary>
        public Vector3 LastMoveDirection { get; private set; }

        #endregion

        #region Constructors

        public BotInput(BotSettings settings)
        {
            m_Settings = settings;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Raises the input events for one frame. Move and sprint are raised every frame on purpose:
        /// the real input handler runs in the bot process too and can overwrite those channels.
        /// </summary>
        public void Apply(BotCommand command, BotContext context)
        {
            Vector2 move = BotMath.WorldToMoveInput(command.MoveDirection, context.CameraForward);
            m_Settings.OnMoveInput.Raise(move);
            LastMoveDirection = BotMath.Flatten(command.MoveDirection);

            m_Settings.OnSprintStateChanged.Raise(command.Sprint);
            m_SprintHeld = command.Sprint;

            if (m_JumpReleaseTime >= 0f && context.Time >= m_JumpReleaseTime)
            {
                m_Settings.OnJumpReleased.Raise();
                m_JumpReleaseTime = -1f;
            }

            if (command.Jump && m_JumpReleaseTime < 0f)
            {
                m_Settings.OnJumpPressed.Raise();
                m_JumpReleaseTime = context.Time + m_Settings.JumpHoldTime;
            }

            if (command.HasLookDirection)
            {
                float yaw = BotMath.YawError(context.CameraForward, command.LookDirection);
                float pitch = BotMath.PitchError(context.CameraForward, command.LookDirection);
                Vector2 delta = BotMath.LookDelta(yaw, pitch, m_Settings.LookGain, m_Settings.MaxTurnSpeed * context.DeltaTime, m_Settings.LookDeadZone);
                if (m_Settings.InvertLookX) delta.x = -delta.x;
                if (m_Settings.InvertLookY) delta.y = -delta.y;
                if (delta != Vector2.zero) m_Settings.OnLookInput.Raise(delta);
            }

            // Aiming is a toggle: raise the event only when the wanted and the actual state differ.
            if (context.CanShoot && command.WantAim != context.IsAiming && context.Time >= m_NextAimToggleTime)
            {
                m_Settings.OnSecondaryActionPressed.Raise();
                m_NextAimToggleTime = context.Time + m_Settings.AimToggleCooldown;
            }

            // The weapon accepts a shot only on the press and only while aiming.
            bool hold = command.WantFire && context.CanShoot && context.IsAiming;
            if (hold && !m_FireHeld)
            {
                m_Settings.OnPrimaryActionPressed.Raise();
                m_FireHeld = true;
            }
            else if (!hold && m_FireHeld)
            {
                m_Settings.OnPrimaryActionReleased.Raise();
                m_FireHeld = false;
            }
        }

        /// <summary>
        /// Releases everything: move, sprint, fire and jump. Call it every frame while the player is dead
        /// or a menu is open.
        /// </summary>
        public void ReleaseAll()
        {
            m_Settings.OnMoveInput.Raise(Vector2.zero);
            LastMoveDirection = Vector3.zero;

            if (m_SprintHeld)
            {
                m_Settings.OnSprintStateChanged.Raise(false);
                m_SprintHeld = false;
            }

            if (m_FireHeld)
            {
                m_Settings.OnPrimaryActionReleased.Raise();
                m_FireHeld = false;
            }

            if (m_JumpReleaseTime >= 0f)
            {
                m_Settings.OnJumpReleased.Raise();
                m_JumpReleaseTime = -1f;
            }
        }

        #endregion
    }
}
