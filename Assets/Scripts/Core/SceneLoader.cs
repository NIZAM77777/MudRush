using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MudRider.Core
{
    /// <summary>
    /// Loads scenes asynchronously behind a fade overlay. Lives on the persistent GameManager object.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] private float fadeDuration = 0.35f;
        [SerializeField] private Color fadeColor = new Color(0.05f, 0.08f, 0.05f, 1f);

        private Canvas _canvas;
        private Image _fadeImage;
        private bool _isLoading;

        public bool IsLoading => _isLoading;
        public event Action<SceneId> OnSceneLoaded;

        private void Awake()
        {
            BuildOverlay();
        }

        private void BuildOverlay()
        {
            var canvasGo = new GameObject("SceneFadeCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 5000;
            canvasGo.AddComponent<CanvasScaler>();

            var imageGo = new GameObject("Fade");
            imageGo.transform.SetParent(canvasGo.transform, false);
            _fadeImage = imageGo.AddComponent<Image>();
            _fadeImage.color = fadeColor;
            _fadeImage.raycastTarget = true;
            var rect = _fadeImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            SetFadeAlpha(0f);
        }

        private void SetFadeAlpha(float alpha)
        {
            var c = fadeColor;
            c.a = alpha;
            _fadeImage.color = c;
            _fadeImage.raycastTarget = alpha > 0.01f;
        }

        public static string SceneName(SceneId id)
        {
            return id.ToString();
        }

        public void Load(SceneId sceneId, Action onComplete = null)
        {
            if (_isLoading)
            {
                return;
            }

            StartCoroutine(LoadRoutine(sceneId, onComplete));
        }

        private IEnumerator LoadRoutine(SceneId sceneId, Action onComplete)
        {
            _isLoading = true;
            Time.timeScale = 1f;

            yield return Fade(0f, 1f);

            var op = SceneManager.LoadSceneAsync(SceneName(sceneId), LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[SceneLoader] Scene '{SceneName(sceneId)}' is not in Build Settings.");
                _isLoading = false;
                yield return Fade(1f, 0f);
                yield break;
            }

            while (!op.isDone)
            {
                yield return null;
            }

            // Give the new scene one frame to run Awake/Start before revealing it.
            yield return null;
            Resources.UnloadUnusedAssets();

            OnSceneLoaded?.Invoke(sceneId);
            onComplete?.Invoke();

            yield return Fade(1f, 0f);
            _isLoading = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            SetFadeAlpha(from);
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                SetFadeAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration)));
                yield return null;
            }

            SetFadeAlpha(to);
        }
    }
}
