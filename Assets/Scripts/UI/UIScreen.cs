using System.Collections;
using UnityEngine;

namespace MudRider.UI
{
    /// <summary>
    /// Base for full-screen panels: fade + scale in/out on unscaled time, with a CanvasGroup.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIScreen : MonoBehaviour
    {
        [SerializeField] private float transitionDuration = 0.22f;
        [SerializeField] private bool scaleIn = true;
        [SerializeField] private RectTransform scaleTarget;

        private CanvasGroup _group;
        private Coroutine _transition;

        public bool IsVisible { get; private set; }

        protected CanvasGroup Group
        {
            get
            {
                if (_group == null) _group = GetComponent<CanvasGroup>();
                return _group;
            }
        }

        protected virtual void Awake()
        {
            if (scaleTarget == null && transform.childCount > 0) scaleTarget = transform.GetChild(0) as RectTransform;
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            IsVisible = true;
            Group.interactable = true;
            Group.blocksRaycasts = true;
            StartTransition(1f, false);
            OnShown();
        }

        public virtual void Hide(bool instant = false)
        {
            if (!gameObject.activeSelf) return;
            IsVisible = false;
            Group.interactable = false;
            Group.blocksRaycasts = false;
            if (instant)
            {
                if (_transition != null) StopCoroutine(_transition);
                Group.alpha = 0f;
                gameObject.SetActive(false);
                OnHidden();
                return;
            }
            StartTransition(0f, true);
        }

        protected virtual void OnShown() { }
        protected virtual void OnHidden() { }

        public void SetInteractable(bool interactable)
        {
            Group.interactable = interactable;
        }

        private void StartTransition(float targetAlpha, bool deactivateAtEnd)
        {
            if (_transition != null) StopCoroutine(_transition);
            if (!gameObject.activeInHierarchy)
            {
                Group.alpha = targetAlpha;
                if (deactivateAtEnd) gameObject.SetActive(false);
                return;
            }
            _transition = StartCoroutine(Transition(targetAlpha, deactivateAtEnd));
        }

        private IEnumerator Transition(float targetAlpha, bool deactivateAtEnd)
        {
            float startAlpha = Group.alpha;
            float t = 0f;
            Vector3 startScale = scaleTarget != null ? scaleTarget.localScale : Vector3.one;
            Vector3 endScale = Vector3.one;
            if (scaleIn && scaleTarget != null)
            {
                if (targetAlpha > 0.5f) { startScale = Vector3.one * 0.92f; endScale = Vector3.one; }
                else { endScale = Vector3.one * 0.96f; }
            }

            while (t < transitionDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / transitionDuration));
                Group.alpha = Mathf.Lerp(startAlpha, targetAlpha, k);
                if (scaleIn && scaleTarget != null) scaleTarget.localScale = Vector3.Lerp(startScale, endScale, k);
                yield return null;
            }

            Group.alpha = targetAlpha;
            if (scaleIn && scaleTarget != null) scaleTarget.localScale = Vector3.one;
            _transition = null;
            if (deactivateAtEnd)
            {
                gameObject.SetActive(false);
                OnHidden();
            }
        }
    }
}
