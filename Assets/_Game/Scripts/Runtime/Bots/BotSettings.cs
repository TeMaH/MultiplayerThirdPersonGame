using Blocks.Gameplay.Core;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Input channels and tuning for the bot. The asset lives at Assets/_Game/Resources/BotSettings.asset
    /// and is loaded with <see cref="Resources.Load{T}(string)"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "BotSettings", menuName = "Game/Bots/Bot Settings")]
    public class BotSettings : ScriptableObject
    {
        #region Constants

        /// <summary>Path of the asset inside a Resources folder.</summary>
        public const string ResourcePath = "BotSettings";

        #endregion

        #region Fields & Properties

        [Header("Input Events (same assets as CoreInputHandler / ShooterInputHandler)")]
        [SerializeField] private Vector2Event onMoveInput;
        [SerializeField] private Vector2Event onLookInput;
        [SerializeField] private GameEvent onJumpPressed;
        [SerializeField] private GameEvent onJumpReleased;
        [SerializeField] private BoolEvent onSprintStateChanged;
        [SerializeField] private GameEvent onPrimaryActionPressed;
        [SerializeField] private GameEvent onPrimaryActionReleased;
        [Tooltip("Toggles aiming (ShooterAddon listens to it as onAimToggled).")]
        [SerializeField] private GameEvent onSecondaryActionPressed;
        [SerializeField] private GameEvent onReloadPressed;

        [Header("General")]
        [SerializeField] private BotProfile defaultProfile = BotProfile.Duel;
        [Tooltip("0 = new seed every run.")]
        [SerializeField] private int randomSeed;
        [SerializeField] private bool showOverlay = true;

        [Header("Connection")]
        [SerializeField] private float connectRetryInterval = 3f;
        [SerializeField] private float connectTimeout = 10f;

        [Header("Look")]
        [Tooltip("Max look input per second (degrees at sensitivity 1).")]
        [SerializeField] private float maxTurnSpeed = 360f;
        [Tooltip("Part of the angle error sent per frame.")]
        [SerializeField] private float lookGain = 0.35f;
        [Tooltip("Errors below this angle (degrees) are ignored.")]
        [SerializeField] private float lookDeadZone = 0.5f;
        [SerializeField] private bool invertLookX;
        [SerializeField] private bool invertLookY;

        [Header("Perception")]
        [SerializeField] private float targetScanInterval = 0.25f;
        [Tooltip("Height of the aim point above the target's feet.")]
        [SerializeField] private float aimPointHeight = 1.2f;
        [Tooltip("Height of the bot's eyes above its feet, for line of sight checks.")]
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float obstacleCheckDistance = 1.5f;
        [SerializeField] private float stuckCheckInterval = 1f;
        [SerializeField] private float stuckMinDistance = 0.3f;

        [Header("Movement")]
        [SerializeField] private float strafeIntervalMin = 1f;
        [SerializeField] private float strafeIntervalMax = 2f;
        [SerializeField] private float jumpChancePerSecond = 0.15f;
        [SerializeField] private float jumpHoldTime = 0.2f;
        [SerializeField] private float wanderTurnIntervalMin = 2f;
        [SerializeField] private float wanderTurnIntervalMax = 4f;

        [Header("Combat")]
        [SerializeField] private float reactionTime = 0.25f;
        [SerializeField] private float maxEngageDistance = 40f;
        [SerializeField] private float preferredDistanceMin = 6f;
        [SerializeField] private float preferredDistanceMax = 15f;
        [SerializeField] private float loseTargetTime = 2f;
        [SerializeField] private float aimErrorDegrees = 1.5f;
        [SerializeField] private float aimErrorResampleInterval = 0.5f;
        [SerializeField] private float fireAngleThreshold = 3f;
        [Tooltip("Time aiming must be on before the first shot.")]
        [SerializeField] private float aimSettleTime = 0.2f;
        [SerializeField] private float aimToggleCooldown = 0.4f;
        [SerializeField] private float burstDuration = 0.6f;
        [SerializeField] private float burstPause = 0.35f;

        public Vector2Event OnMoveInput => onMoveInput;
        public Vector2Event OnLookInput => onLookInput;
        public GameEvent OnJumpPressed => onJumpPressed;
        public GameEvent OnJumpReleased => onJumpReleased;
        public BoolEvent OnSprintStateChanged => onSprintStateChanged;
        public GameEvent OnPrimaryActionPressed => onPrimaryActionPressed;
        public GameEvent OnPrimaryActionReleased => onPrimaryActionReleased;
        public GameEvent OnSecondaryActionPressed => onSecondaryActionPressed;
        public GameEvent OnReloadPressed => onReloadPressed;

        public BotProfile DefaultProfile => defaultProfile;
        public int RandomSeed => randomSeed;
        public bool ShowOverlay => showOverlay;

        public float ConnectRetryInterval => connectRetryInterval;
        public float ConnectTimeout => connectTimeout;

        public float MaxTurnSpeed => maxTurnSpeed;
        public float LookGain => lookGain;
        public float LookDeadZone => lookDeadZone;
        public bool InvertLookX => invertLookX;
        public bool InvertLookY => invertLookY;

        public float TargetScanInterval => targetScanInterval;
        public float AimPointHeight => aimPointHeight;
        public float EyeHeight => eyeHeight;
        public float ObstacleCheckDistance => obstacleCheckDistance;
        public float StuckCheckInterval => stuckCheckInterval;
        public float StuckMinDistance => stuckMinDistance;

        public float StrafeIntervalMin => strafeIntervalMin;
        public float StrafeIntervalMax => strafeIntervalMax;
        public float JumpChancePerSecond => jumpChancePerSecond;
        public float JumpHoldTime => jumpHoldTime;
        public float WanderTurnIntervalMin => wanderTurnIntervalMin;
        public float WanderTurnIntervalMax => wanderTurnIntervalMax;

        public float ReactionTime => reactionTime;
        public float MaxEngageDistance => maxEngageDistance;
        public float PreferredDistanceMin => preferredDistanceMin;
        public float PreferredDistanceMax => preferredDistanceMax;
        public float LoseTargetTime => loseTargetTime;
        public float AimErrorDegrees => aimErrorDegrees;
        public float AimErrorResampleInterval => aimErrorResampleInterval;
        public float FireAngleThreshold => fireAngleThreshold;
        public float AimSettleTime => aimSettleTime;
        public float AimToggleCooldown => aimToggleCooldown;
        public float BurstDuration => burstDuration;
        public float BurstPause => burstPause;

        #endregion
    }
}
