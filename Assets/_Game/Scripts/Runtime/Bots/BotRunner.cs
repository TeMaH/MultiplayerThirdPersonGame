using Blocks.Gameplay.Core;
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

        #endregion

        #region Unity Methods

        private void OnDestroy()
        {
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

        #endregion

        #region Public Methods

        /// <summary>Stores the launch options and settings and makes this the running bot.</summary>
        public void Initialize(BotLaunchOptions options, BotSettings settings)
        {
            m_Options = options;
            m_Settings = settings;
            Instance = this;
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
                Debug.Log($"[Bot] Player spawned: {playerObject.name}.");
            }

            bool isActive = m_PlayerState != null && m_PlayerState.IsActive;
            if (isActive != m_WasActive)
            {
                Debug.Log(isActive ? "[Bot] Player is active." : "[Bot] Player eliminated, waiting for respawn.");
                m_WasActive = isActive;
            }

            m_Status = isActive ? "Playing" : "Dead";
        }

        #endregion
    }
}
