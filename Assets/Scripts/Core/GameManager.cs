using MudRider.Save;
using UnityEngine;

namespace MudRider.Core
{
    /// <summary>
    /// Persistent root object. Created by GameBootstrap in the Boot scene, or lazily by
    /// <see cref="EnsureExists"/> when a developer presses Play directly in another scene.
    /// Owns the SceneLoader, AudioManager and AdManager components and saves on pause/quit.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public static bool Exists => Instance != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ServiceInitializer.Initialize(this);
        }

        /// <summary>
        /// Makes sure the service root exists. Scenes call this in Awake so they work when run directly.
        /// </summary>
        public static GameManager EnsureExists()
        {
            if (Instance != null)
            {
                return Instance;
            }

            var existing = FindFirstObjectByType<GameManager>();
            if (existing != null)
            {
                return existing;
            }

            var go = new GameObject("GameManager");
            return go.AddComponent<GameManager>();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private void SaveNow()
        {
            if (GameServices.TryGet<SaveManager>(out var save))
            {
                save.Save();
            }
        }
    }
}
