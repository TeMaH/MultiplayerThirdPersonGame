using Blocks.Gameplay.Core;
using Blocks.Gameplay.Shooter;
using Unity.Netcode;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Runs one bot client: connects to the host, keeps reconnecting, and tracks the bot's own player.
    /// Behaviour is added on top of this in later parts.
    /// </summary>
    public class BotRunner : MonoBehaviour
    {
        #region Fields & Properties

        /// <summary>The running bot, or null when no bot runs in this process.</summary>
        public static BotRunner Instance { get; private set; }

        private BotLaunchOptions m_Options;
        private BotSettings m_Settings;
        private bool m_IsInitialized;
        private float m_NextConnectTime;
        private float m_ConnectStartedTime = -1f;
        private bool m_WasConnected;
        private NetworkObject m_PlayerObject;
        private CorePlayerState m_PlayerState;
        private bool m_WasActive;
        private string m_Status = "Starting";
        private IBotBehaviour m_Behaviour;
        private BotPerception m_Perception;
        private BotInput m_Input;
        private readonly BotContext m_Context = new BotContext();
        private AimController m_AimController;
        private WeaponController m_WeaponController;
        private GUIStyle m_OverlayStyle;

        #endregion

        #region Unity Methods

        private void OnDestroy()
        {
            m_Input?.ReleaseAll();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!m_IsInitialized)
            {
                return;
            }

            if (!UpdateConnection())
            {
                return;
            }

            UpdatePlayer();
        }

        private void OnGUI()
        {
            if (!m_IsInitialized || !m_Settings.ShowOverlay)
            {
                return;
            }

            if (m_OverlayStyle == null)
            {
                m_OverlayStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                m_OverlayStyle.normal.textColor = Color.yellow;
            }

            string behaviourState = m_Behaviour != null ? m_Behaviour.DebugState : "-";
            GUI.Label(
                new Rect(10f, 10f, 1200f, 24f),
                $"[BOT] {m_Options.Profile} | {m_Status} | {behaviourState} | aim {m_Context.IsAiming} | targets {m_Context.Targets.Count}",
                m_OverlayStyle);
        }

        #endregion

        #region Public Methods

        /// <summary>Stores the launch options and settings and makes this the running bot.</summary>
        public void Initialize(BotLaunchOptions options, BotSettings settings)
        {
            m_Options = options;
            m_Settings = settings;
            Instance = this;

            int seed = settings.RandomSeed != 0 ? settings.RandomSeed : System.Environment.TickCount;
            m_Context.Random = new System.Random(seed);
            m_Behaviour = BotBehaviourFactory.Create(options.Profile);
            m_Perception = new BotPerception();
            m_Input = new BotInput(settings);
            Debug.Log($"[Bot] Behaviour {m_Behaviour.Name}, seed {seed}.");

            m_IsInitialized = true;
        }

        #endregion

        #region Private Methods

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        /// <summary>Connects the client and keeps it connected. Returns true when the client is connected.</summary>
        private bool UpdateConnection()
        {
            var networkManager = GameNetworkManager.Instance;
            if (networkManager == null)
            {
                m_Status = "Waiting for NetworkManager";
                return false;
            }

            if (networkManager.IsConnectedClient)
            {
                if (!m_WasConnected)
                {
                    m_WasConnected = true;
                    m_ConnectStartedTime = -1f;
                    Debug.Log($"[Bot] Connected as client {networkManager.LocalClientId}.");
                }

                return true;
            }

            if (m_WasConnected)
            {
                m_WasConnected = false;
                m_PlayerObject = null;
                m_PlayerState = null;
                m_Input.ReleaseAll();
                Debug.Log("[Bot] Disconnected. Will reconnect.");
            }

            var state = networkManager.NetworkState.ConnectionState;
            if (state == GameNetworkManager.ConnectionStates.Connecting)
            {
                if (m_ConnectStartedTime >= 0f && Time.unscaledTime - m_ConnectStartedTime > m_Settings.ConnectTimeout)
                {
                    Debug.LogWarning("[Bot] Connection timed out, retrying.");
                    networkManager.Disconnect();
                    m_ConnectStartedTime = -1f;
                    m_NextConnectTime = Time.unscaledTime + m_Settings.ConnectRetryInterval;
                }

                m_Status = "Connecting";
                return false;
            }

            if (networkManager.IsListening)
            {
                m_Status = "Network already running";
                return false;
            }

            if (Time.unscaledTime < m_NextConnectTime)
            {
                m_Status = "Waiting to reconnect";
                return false;
            }

            m_NextConnectTime = Time.unscaledTime + m_Settings.ConnectRetryInterval;
            m_ConnectStartedTime = Time.unscaledTime;
            Debug.Log("[Bot] Connecting to host...");
            networkManager.StartClientConnection();
            m_Status = "Connecting";
            return false;
        }

        /// <summary>Finds the bot's own player object and logs when it spawns or is eliminated.</summary>
        private void UpdatePlayer()
        {
            var playerObject = NetworkManager.Singleton.LocalClient?.PlayerObject;
            if (playerObject == null)
            {
                m_Status = "Waiting for player spawn";
                return;
            }

            if (playerObject != m_PlayerObject)
            {
                m_PlayerObject = playerObject;
                m_PlayerState = playerObject.GetComponent<CorePlayerState>();
                m_WasActive = false;
                m_AimController = playerObject.GetComponentInChildren<AimController>();
                m_WeaponController = playerObject.GetComponentInChildren<WeaponController>();
                m_Behaviour.Reset();
                m_Perception.Reset();
                Debug.Log($"[Bot] Player spawned: {playerObject.name}.");
            }

            bool isActive = m_PlayerState != null && m_PlayerState.IsActive;
            if (isActive != m_WasActive)
            {
                Debug.Log(isActive ? "[Bot] Player is active." : "[Bot] Player eliminated, waiting for respawn.");
                if (isActive)
                {
                    m_Behaviour.Reset();
                }
                else
                {
                    m_Input.ReleaseAll();
                }

                m_WasActive = isActive;
            }

            m_Status = isActive ? "Playing" : "Dead";
            if (!isActive)
            {
                // Keep the channels quiet every frame: the real input handler may write to them too.
                m_Input.ReleaseAll();
                return;
            }

            if (!GameManager.IsGameplayInputAllowed)
            {
                m_Input.ReleaseAll();
                m_Status = "Menu open";
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                m_Status = "No camera";
                return;
            }

            m_Context.Time = Time.time;
            m_Context.DeltaTime = Time.deltaTime;
            m_Context.SelfPosition = m_PlayerState.transform.position;
            m_Context.CameraPosition = camera.transform.position;
            m_Context.CameraForward = camera.transform.forward;
            m_Context.CanShoot = m_AimController != null && m_WeaponController != null;
            m_Context.IsAiming = m_AimController != null && m_AimController.IsAiming;
            m_Perception.Fill(m_Context, m_PlayerState, m_Input.LastMoveDirection, m_Settings);

            BotCommand command = m_Behaviour.Tick(m_Context, m_Settings);
            m_Input.Apply(command, m_Context);
        }

        #endregion
    }
}
