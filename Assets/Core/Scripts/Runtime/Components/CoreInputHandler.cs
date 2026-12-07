using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Handles core player input using Unity's Input System and broadcasts actions via GameEvents.
    /// This component handles core movement inputs (Move, Look, Jump, Sprint).
    /// </summary>
    public class CoreInputHandler : NetworkBehaviour
    {
        #region Fields

        [Header("Core Game Events")]
        [Tooltip("Raised when the player provides movement input.")]
        [SerializeField] private Vector2Event onMoveInput;
        [Tooltip("Raised when the player provides look/camera input.")]
        [SerializeField] private Vector2Event onLookInput;
        [Tooltip("Raised when the jump button is pressed.")]
        [SerializeField] private GameEvent onJumpPressed;
        [Tooltip("Raised when the jump button is released.")]
        [SerializeField] private GameEvent onJumpReleased;
        [Tooltip("Raised when the sprint state changes (pressed or released).")]
        [SerializeField] private BoolEvent onSprintStateChanged;
        [Tooltip("Raised when the primary action button is pressed.")]
        [SerializeField] private GameEvent onPrimaryActionPressed;
        [Tooltip("Raised when the primary action button is released.")]
        [SerializeField] private GameEvent onPrimaryActionReleased;

        private GameplayInputSystem_Actions m_InputActions;
        private GameManager m_GameManager;

        #endregion

        #region Unity Lifecycle & Network Callbacks

        private void Awake()
        {
            m_InputActions = new GameplayInputSystem_Actions();
        }

        public override void OnNetworkSpawn()
        {
            if (IsOwner && m_InputActions != null)
            {
                RegisterInputActions();
                SubscribeToMenuState();
                RefreshInputEnabled();
            }
        }

        public override void OnDestroy()
        {
            UnsubscribeFromMenuState();

            // Dispose the generated input wrapper so its InputActionAsset is destroyed with this player
            if (m_InputActions != null)
            {
                m_InputActions.Dispose();
                m_InputActions = null;
            }

            base.OnDestroy();
        }

        public override void OnNetworkDespawn()
        {
            UnsubscribeFromMenuState();

            if (IsOwner && m_InputActions != null)
            {
                m_InputActions.Player.Disable();
                UnregisterInputActions();
            }
        }

        #endregion

        #region Input Registration

        private void RegisterInputActions()
        {
            m_InputActions.Player.Move.performed += HandleMove;
            m_InputActions.Player.Move.canceled += HandleMove;

            m_InputActions.Player.Look.performed += HandleLook;
            m_InputActions.Player.Look.canceled += HandleLook;

            m_InputActions.Player.Jump.performed += HandleJumpPressed;
            m_InputActions.Player.Jump.canceled += HandleJumpReleased;

            m_InputActions.Player.Sprint.started += HandleSprintState;
            m_InputActions.Player.Sprint.canceled += HandleSprintState;

            m_InputActions.Player.PrimaryAction.started += HandlePrimaryActionPressed;
            m_InputActions.Player.PrimaryAction.canceled += HandlePrimaryActionReleased;
        }

        private void UnregisterInputActions()
        {
            m_InputActions.Player.Move.performed -= HandleMove;
            m_InputActions.Player.Move.canceled -= HandleMove;

            m_InputActions.Player.Look.performed -= HandleLook;
            m_InputActions.Player.Look.canceled -= HandleLook;

            m_InputActions.Player.Jump.performed -= HandleJumpPressed;
            m_InputActions.Player.Jump.canceled -= HandleJumpReleased;

            m_InputActions.Player.Sprint.started -= HandleSprintState;
            m_InputActions.Player.Sprint.canceled -= HandleSprintState;

            m_InputActions.Player.PrimaryAction.started -= HandlePrimaryActionPressed;
            m_InputActions.Player.PrimaryAction.canceled -= HandlePrimaryActionReleased;
        }

        private void SubscribeToMenuState()
        {
            UnsubscribeFromMenuState();

            m_GameManager = GameManager.Instance;
            if (m_GameManager != null)
            {
                m_GameManager.MenuStateChanged += HandleMenuStateChanged;
            }
        }

        private void UnsubscribeFromMenuState()
        {
            if (m_GameManager != null)
            {
                m_GameManager.MenuStateChanged -= HandleMenuStateChanged;
                m_GameManager = null;
            }
        }

        #endregion

        #region Input Handlers

        private void HandleMenuStateChanged(GameManager.MenuStates state) => RefreshInputEnabled();

        /// <summary>
        /// Gameplay input is on only while the game has the player's attention (see <see cref="GameManager.MenuState"/>).
        /// Turning the action map off also releases every held key, so a key held while the menu opens
        /// does not keep the player moving. When it comes back on, movement and sprint that are still held resume.
        /// </summary>
        private void RefreshInputEnabled()
        {
            if (!IsOwner || m_InputActions == null) return;

            if (GameManager.IsGameplayInputAllowed)
            {
                m_InputActions.Player.Enable();
            }
            else
            {
                m_InputActions.Player.Disable();
            }
        }

        private void HandleMove(InputAction.CallbackContext context) => onMoveInput?.Raise(context.ReadValue<Vector2>());
        private void HandleLook(InputAction.CallbackContext context) => onLookInput?.Raise(context.ReadValue<Vector2>());
        private void HandleJumpPressed(InputAction.CallbackContext context) => onJumpPressed?.Raise();
        private void HandleJumpReleased(InputAction.CallbackContext context) => onJumpReleased?.Raise();
        private void HandleSprintState(InputAction.CallbackContext context) => onSprintStateChanged?.Raise(context.ReadValueAsButton());
        private void HandlePrimaryActionPressed(InputAction.CallbackContext context) => onPrimaryActionPressed?.Raise();
        private void HandlePrimaryActionReleased(InputAction.CallbackContext context) => onPrimaryActionReleased?.Raise();

        #endregion
    }
}
