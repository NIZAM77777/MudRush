using System;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Trigger at the end of the track. Fires once when the bike crosses it.
    /// </summary>
    public class FinishLine : MonoBehaviour
    {
        private bool _triggered;

        public bool Triggered => _triggered;
        public event Action OnFinished;

        public void Configure()
        {
            gameObject.layer = GameLayers.Trigger;
            tag = GameLayers.TagFinish;
            var col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 10f);
            col.offset = new Vector2(0f, 4.5f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered) return;
            int layer = other.gameObject.layer;
            if (layer != GameLayers.BikeChassis && layer != GameLayers.Wheel) return;
            _triggered = true;
            OnFinished?.Invoke();
        }

        public void ResetFinish()
        {
            _triggered = false;
        }
    }
}
