using System;
using MudRider.Audio;
using MudRider.Core;
using MudRider.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MudRider.UI
{
    /// <summary>Plays a click sound and a quick press animation on any Button it sits on.</summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonSfx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private bool isBackButton;
        private Vector3 _scale;

        private void Awake()
        {
            _scale = transform.localScale;
            GetComponent<Button>().onClick.AddListener(() =>
            {
                if (!GameServices.TryGet<AudioManager>(out var audio)) return;
                if (isBackButton) audio.PlayBack(); else audio.PlayClick();
            });
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (GetComponent<Button>().interactable) transform.localScale = _scale * 0.95f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.localScale = _scale;
        }

        private void OnDisable()
        {
            transform.localScale = _scale;
        }
    }

    /// <summary>Shows the wallet balance and keeps it updated, counting up smoothly.</summary>
    public class CoinDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private float countSpeed = 6f;

        private CurrencyManager _currency;
        private float _shown;
        private int _target;

        private void OnEnable()
        {
            if (GameServices.TryGet(out _currency))
            {
                _currency.OnBalanceChanged -= HandleChanged;
                _currency.OnBalanceChanged += HandleChanged;
                _target = _currency.Balance;
                _shown = _target;
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (_currency != null) _currency.OnBalanceChanged -= HandleChanged;
        }

        private void HandleChanged(int balance)
        {
            _target = balance;
        }

        private void Update()
        {
            if (Mathf.Abs(_shown - _target) < 0.5f) { if ((int)_shown != _target) { _shown = _target; Refresh(); } return; }
            _shown = Mathf.Lerp(_shown, _target, Time.unscaledDeltaTime * countSpeed);
            if (Mathf.Abs(_shown - _target) < 1f) _shown = _target;
            Refresh();
        }

        private void Refresh()
        {
            if (label != null) label.text = Mathf.RoundToInt(_shown).ToString("N0");
        }
    }

    /// <summary>Three star images toggled on/off.</summary>
    public class StarDisplay : MonoBehaviour
    {
        [SerializeField] private Image[] stars = new Image[3];
        [SerializeField] private Color onColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color offColor = new Color(0.25f, 0.28f, 0.24f);

        public void Set(int count)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                stars[i].color = i < count ? onColor : offColor;
            }
        }

        public void SetColors(Color on, Color off)
        {
            onColor = on;
            offColor = off;
        }

        public Image GetStar(int index) => index >= 0 && index < stars.Length ? stars[index] : null;
    }

    /// <summary>Applies the device safe area to a full-stretch RectTransform.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void OnEnable() => Apply();
        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || _lastScreen.x != Screen.width || _lastScreen.y != Screen.height) Apply();
        }

        private void Apply()
        {
            var rt = (RectTransform)transform;
            var safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var min = safe.position;
            var max = safe.position + safe.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Simple pulse animation for attention-grabbing elements (Play button, Daily Reward badge).</summary>
    public class UIPulse : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.04f;
        [SerializeField] private float speed = 2.2f;
        private Vector3 _base;
        private void OnEnable() { _base = transform.localScale; }
        private void OnDisable() { transform.localScale = _base; }
        private void Update()
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * speed) * amplitude;
            transform.localScale = _base * s;
        }
    }

    /// <summary>Fades and slides a short message in and out (used for "CHECKPOINT", "FINISH!").</summary>
    public class UIToast : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private float holdTime = 1.1f;
        private float _timer;

        private void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();
            group.alpha = 0f;
        }

        public void Show(string message)
        {
            if (label != null) label.text = message;
            _timer = holdTime;
            group.alpha = 1f;
            transform.localScale = Vector3.one * 1.15f;
        }

        private void Update()
        {
            if (_timer <= 0f && group.alpha <= 0f) return;
            _timer -= Time.unscaledDeltaTime;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);
            if (_timer <= 0f)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 3f);
            }
        }
    }
}
