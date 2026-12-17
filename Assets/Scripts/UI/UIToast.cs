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
