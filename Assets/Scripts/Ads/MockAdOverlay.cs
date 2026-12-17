using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.Ads
{
    /// <summary>
    /// Full-screen fake advertisement used by <see cref="MockAdProvider"/>. Built in code so it needs no prefab.
    /// </summary>
    public class MockAdOverlay : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _fullscreen;
        private GameObject _banner;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _countdown;
        private Button _closeButton;
        private Button _skipButton;
        private Action<bool> _onClosed;
        private bool _rewardedFlow;
        private Coroutine _routine;

        private void Awake()
        {
            Build();
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 6000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            _fullscreen = new GameObject("FullscreenAd");
            _fullscreen.transform.SetParent(transform, false);
            var bg = _fullscreen.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.08f, 0.1f, 0.98f);
            Stretch(bg.rectTransform);

            _title = MakeText(_fullscreen.transform, "Title", "TEST AD", 64, new Vector2(0, 120));
            _countdown = MakeText(_fullscreen.transform, "Countdown", "", 40, new Vector2(0, 20));
            MakeText(_fullscreen.transform, "Hint", "This is a placeholder shown by the Mock ad provider.\nNo real advertisement is loaded.", 28, new Vector2(0, -80));

            _closeButton = MakeButton(_fullscreen.transform, "Close", "CLOSE", new Vector2(0, -220), () => Finish(_rewardedFlow));
            _skipButton = MakeButton(_fullscreen.transform, "Skip", "SKIP (no reward)", new Vector2(0, -320), () => Finish(false));

            _banner = new GameObject("Banner");
            _banner.transform.SetParent(transform, false);
            var bannerImg = _banner.AddComponent<Image>();
            bannerImg.color = new Color(0.15f, 0.15f, 0.18f, 0.95f);
            var rt = bannerImg.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(640, 100);
            rt.anchoredPosition = Vector2.zero;
            MakeText(_banner.transform, "BannerText", "TEST BANNER AD", 30, Vector2.zero);

            _fullscreen.SetActive(false);
            _banner.SetActive(false);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            var rt = tmp.rectTransform;
            rt.sizeDelta = new Vector2(1400, 160);
            rt.anchoredPosition = pos;
            return tmp;
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 pos, Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.95f, 0.55f, 0.1f);
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(420, 90);
            rt.anchoredPosition = pos;
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(() => onClick?.Invoke());
            var text = MakeText(go.transform, "Label", label, 32, Vector2.zero);
            text.rectTransform.sizeDelta = rt.sizeDelta;
            text.color = Color.black;
            return button;
        }

        public void Show(string title, bool rewarded, Action<bool> onClosed)
        {
            _onClosed = onClosed;
            _rewardedFlow = rewarded;
            _title.text = title;
            _fullscreen.SetActive(true);
            _closeButton.gameObject.SetActive(false);
            _skipButton.gameObject.SetActive(rewarded);
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(CountdownRoutine(rewarded ? 3f : 2f));
        }

        private IEnumerator CountdownRoutine(float seconds)
        {
            float remaining = seconds;
            while (remaining > 0f)
            {
                _countdown.text = $"Reward in {Mathf.CeilToInt(remaining)}s";
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            _countdown.text = _rewardedFlow ? "Reward earned! Close to continue." : "";
            _closeButton.gameObject.SetActive(true);
            _skipButton.gameObject.SetActive(false);
        }

        private void Finish(bool rewarded)
        {
            if (_routine != null) StopCoroutine(_routine);
            _fullscreen.SetActive(false);
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke(rewarded);
        }

        public void ShowBanner(bool show)
        {
            _banner.SetActive(show);
        }
    }
}
