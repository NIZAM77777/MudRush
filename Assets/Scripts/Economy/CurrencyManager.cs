using System;
using MudRider.Save;
using UnityEngine;

namespace MudRider.Economy
{
    /// <summary>
    /// The coin wallet. All balance changes go through here so the balance can never go negative
    /// and listeners (HUD, garage) stay in sync.
    /// </summary>
    public class CurrencyManager
    {
        private readonly SaveManager _save;

        public event Action<int> OnBalanceChanged;

        public CurrencyManager(SaveManager save)
        {
            _save = save;
        }

        public int Balance => _save.Data.coins;

        public bool CanAfford(int amount)
        {
            return amount <= Balance;
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _save.Data.coins = Mathf.Max(0, _save.Data.coins + amount);
            _save.MarkDirty();
            OnBalanceChanged?.Invoke(Balance);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || !CanAfford(amount))
            {
                return false;
            }

            _save.Data.coins -= amount;
            if (_save.Data.coins < 0) _save.Data.coins = 0;
            _save.MarkDirty();
            _save.Save();
            OnBalanceChanged?.Invoke(Balance);
            return true;
        }
    }
}
