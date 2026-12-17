using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MudRider.Input
{
    /// <summary>
    /// A hold-to-activate button. Uses pointer down/up/exit so several fingers can press different
    /// buttons at once, and the state is released even if the finger slides off or the app loses focus.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class TouchControlButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerEnterHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private float pressedScale = 0.92f;
        [SerializeField] private Color pressedTint = new Color(1f, 0.8f, 0.4f, 1f);

        private int _activePointerId = int.MinValue;
        private bool _held;
        private Color _normalBackground;
        private Color _normalIcon;
        private float _opacity = 1f;
        private Vector3 _baseScale = Vector3.one;

        public bool IsHeld => _held;
        public event Action<bool> OnHeldChanged;

        private void Awake()
        {
            if (background == null) background = GetComponent<Image>();
            _normalBackground = background.color;
            if (icon != null) _normalIcon = icon.color;
            _baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            Release();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) Release();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause) Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_held) return;
            _activePointerId = eventData.pointerId;
            SetHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId || _activePointerId == int.MinValue)
            {
                Release();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Sliding a finger off the button releases it; sliding back on re-presses (OnPointerEnter).
            if (_held && eventData.pointerId == _activePointerId)
            {
                SetHeld(false);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_held && eventData.pointerId == _activePointerId && eventData.pointerPress == gameObject)
            {
                SetHeld(true);
            }
        }

        private void Release()
        {
            _activePointerId = int.MinValue;
            SetHeld(false);
        }

        private void SetHeld(bool held)
        {
            if (_held == held) return;
            _held = held;
            transform.localScale = held ? _baseScale * pressedScale : _baseScale;
            ApplyColors();
            OnHeldChanged?.Invoke(held);
        }

        public void SetOpacity(float opacity)
        {
            _opacity = Mathf.Clamp01(opacity);
            ApplyColors();
        }

        public void SetSizeScale(float scale)
        {
            _baseScale = Vector3.one * scale;
            transform.localScale = _held ? _baseScale * pressedScale : _baseScale;
        }

        private void ApplyColors()
        {
            if (background != null)
            {
                var c = _held ? pressedTint : _normalBackground;
                c.a = _normalBackground.a * _opacity;
                background.color = c;
            }

            if (icon != null)
            {
                var c = _normalIcon;
                c.a = _normalIcon.a * Mathf.Clamp01(_opacity + 0.2f);
                icon.color = c;
            }
        }
    }
}
