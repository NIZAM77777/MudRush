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
}
