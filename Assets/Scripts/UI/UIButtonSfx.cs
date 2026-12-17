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
}
