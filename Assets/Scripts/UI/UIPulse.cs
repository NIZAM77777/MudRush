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
}
