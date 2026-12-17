using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    /// <summary>Boot scene splash: logo, studio name and a loading bar.</summary>
    public class SplashScreenUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image progressFill;
        [SerializeField] private TextMeshProUGUI studioLabel;
        [SerializeField] private RectTransform logo;

        private float _shownAt;

        public void Show()
        {
            if (group != null) group.alpha = 1f;
            _shownAt = Time.unscaledTime;
            SetProgress(0f);
        }

        public void SetProgress(float value)
        {
            if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(value);
        }

        private void Update()
        {
            if (logo == null) return;
            float t = Time.unscaledTime - _shownAt;
            float pop = Mathf.SmoothStep(0.85f, 1f, Mathf.Clamp01(t / 0.6f));
            logo.localScale = Vector3.one * pop;
        }
    }
}
