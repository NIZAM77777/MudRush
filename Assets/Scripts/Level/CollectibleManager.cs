using System;
using System.Collections.Generic;
using MudRider.Audio;
using MudRider.Core;
using MudRider.Terrain;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Tracks coin pickups for the current run.
    /// </summary>
    public class CollectibleManager
    {
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly TerrainEffectController _effects;
        private readonly AudioManager _audio;

        public int Collected { get; private set; }
        public int Total => _coins.Count;

        public event Action<int, int> OnCoinCollected; // collected, total

        public CollectibleManager(IEnumerable<Coin> coins, TerrainEffectController effects)
        {
            _effects = effects;
            GameServices.TryGet(out _audio);
            foreach (var coin in coins)
            {
                if (coin == null) continue;
                _coins.Add(coin);
                coin.Register(this);
            }
        }

        public void NotifyCollected(Coin coin)
        {
            Collected++;
            if (_effects != null) _effects.PlayCoin(coin.transform.position);
            if (_audio != null) _audio.PlayCoin();
            OnCoinCollected?.Invoke(Collected, Total);
        }

        /// <summary>Restores every coin for a full restart.</summary>
        public void ResetAll()
        {
            Collected = 0;
            foreach (var coin in _coins)
            {
                if (coin != null) coin.ResetCoin();
            }
            OnCoinCollected?.Invoke(Collected, Total);
        }
    }
}
