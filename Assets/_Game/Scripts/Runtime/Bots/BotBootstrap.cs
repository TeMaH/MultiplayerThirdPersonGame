using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Bots
{
    /// <summary>
    /// Starts the bot or the auto host after a scene is loaded, based on <see cref="BotLaunchOptions"/>.
    /// </summary>
    public static class BotBootstrap
    {
        #region Constants

        private const string SessionSceneMarker = "MultiplayerSession";

        #endregion

        #region Private Methods

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var options = BotLaunchOptions.FromEnvironment();
            if (!options.IsBot && !options.IsAutoHost)
            {
                return;
            }

            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName.Contains(SessionSceneMarker))
            {
                Debug.LogWarning($"[Bot] Scene '{sceneName}' uses Multiplayer Services sessions; bots support direct connection scenes only. Bot disabled.");
                return;
            }

            if (options.IsAutoHost)
            {
                if (Object.FindAnyObjectByType<AutoHostStarter>() != null)
                {
                    return;
                }

                var autoHostObject = new GameObject("[Bot] AutoHost");
                Object.DontDestroyOnLoad(autoHostObject);
                autoHostObject.AddComponent<AutoHostStarter>();
                Debug.Log($"[Bot] AutoHost enabled (source: {options.Source})");
                return;
            }

            if (BotRunner.Instance != null)
            {
                return;
            }

            var settings = Resources.Load<BotSettings>(BotSettings.ResourcePath);
            if (settings == null)
            {
                Debug.LogError("[Bot] BotSettings not found at Assets/_Game/Resources/BotSettings.asset. Bot disabled.");
                return;
            }

            if (options.HasUnknownProfile)
            {
                Debug.LogWarning("[Bot] Unknown bot profile, using Duel.");
            }

            var runnerObject = new GameObject("[Bot] Runner");
            Object.DontDestroyOnLoad(runnerObject);
            runnerObject.AddComponent<BotRunner>().Initialize(options, settings);
            Debug.Log($"[Bot] Enabled: profile {options.Profile} (source: {options.Source})");
        }

        #endregion
    }
}
