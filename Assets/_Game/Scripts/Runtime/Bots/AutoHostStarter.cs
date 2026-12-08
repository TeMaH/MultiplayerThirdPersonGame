using Blocks.Gameplay.Core;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Starts a host on its own in the Multiplayer Play Mode window tagged AutoHost, then removes itself.
    /// </summary>
    public class AutoHostStarter : MonoBehaviour
    {
        #region Constants

        private const float RetryInterval = 3f;

        #endregion

        #region Fields & Properties

        private float m_NextAttemptTime;

        #endregion

        #region Unity Methods

        private void Update()
        {
            var networkManager = GameNetworkManager.Instance;
            if (networkManager == null)
            {
                return;
            }

            if (networkManager.IsListening)
            {
                Debug.Log("[Bot] AutoHost: host is running.");
                Destroy(gameObject);
                return;
            }

            var state = networkManager.NetworkState.ConnectionState;
            if (state != GameNetworkManager.ConnectionStates.None && state != GameNetworkManager.ConnectionStates.Failed)
            {
                return;
            }

            if (Time.unscaledTime < m_NextAttemptTime)
            {
                return;
            }

            m_NextAttemptTime = Time.unscaledTime + RetryInterval;
            Debug.Log("[Bot] AutoHost: starting host.");
            networkManager.StartHostConnection();
        }

        #endregion
    }
}
