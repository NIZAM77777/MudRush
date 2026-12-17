using System.Collections;
using MudRider.UI;
using UnityEngine;

namespace MudRider.Core
{
    /// <summary>
    /// First script to run. Lives in the Boot scene, shows the splash, initialises services and
    /// moves on to the main menu.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private SplashScreenUI splash;
        [SerializeField] private float minimumSplashTime = 1.8f;

        private IEnumerator Start()
        {
            var manager = GameManager.EnsureExists();
            var state = GameServices.Get<GameStateManager>();
            state.SetState(GameState.Boot);

            float startTime = Time.unscaledTime;
            if (splash != null)
            {
                splash.Show();
            }

            // Warm up anything that benefits from a frame or two before the menu appears.
            yield return null;
            Shader.WarmupAllShaders();

            while (Time.unscaledTime - startTime < minimumSplashTime)
            {
                if (splash != null)
                {
                    splash.SetProgress((Time.unscaledTime - startTime) / minimumSplashTime);
                }
                yield return null;
            }

            if (splash != null)
            {
                splash.SetProgress(1f);
            }

            state.SetState(GameState.Menu);
            GameServices.Get<SceneLoader>().Load(SceneId.MainMenu);
        }
    }
}
