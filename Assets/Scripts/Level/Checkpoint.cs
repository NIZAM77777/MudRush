using System;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Trigger gate. Once the bike passes it, crashes respawn here instead of at the start.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Renderer flagRenderer;
        [SerializeField] private Color inactiveColor = new Color(0.9f, 0.9f, 0.9f);
        [SerializeField] private Color activeColor = new Color(0.3f, 0.9f, 0.35f);

        private bool _activated;
        private Vector2 _respawnPosition;

        public bool IsActivated => _activated;
        public Vector2 RespawnPosition => _respawnPosition;
        public event Action<Checkpoint> OnActivated;

        public void Configure(Vector2 respawnPosition)
        {
            _respawnPosition = respawnPosition;
            gameObject.layer = GameLayers.Trigger;
            tag = GameLayers.TagCheckpoint;

            var col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 8f);
            col.offset = new Vector2(0f, 3.5f);

            if (flagRenderer == null) flagRenderer = GetComponentInChildren<Renderer>();
            ApplyColor();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated) return;
            int layer = other.gameObject.layer;
            if (layer != GameLayers.BikeChassis && layer != GameLayers.Wheel) return;
            _activated = true;
            ApplyColor();
            OnActivated?.Invoke(this);
        }

        private void ApplyColor()
        {
            if (flagRenderer == null) return;
            var block = new MaterialPropertyBlock();
            flagRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", _activated ? activeColor : inactiveColor);
            block.SetColor("_Color", _activated ? activeColor : inactiveColor);
            flagRenderer.SetPropertyBlock(block);
        }

        public void ResetCheckpoint()
        {
            _activated = false;
            ApplyColor();
        }
    }

    /// <summary>Remembers the most recent respawn point for the run.</summary>
    public class CheckpointManager
    {
        private readonly Vector2 _start;
        private Checkpoint _active;

        public event Action<Checkpoint> OnCheckpointReached;

        public CheckpointManager(Vector2 startPosition, Checkpoint checkpoint)
        {
            _start = startPosition;
            if (checkpoint != null)
            {
                checkpoint.OnActivated += HandleActivated;
            }
        }

        public bool HasCheckpoint => _active != null && _active.IsActivated;
        public Vector2 RespawnPosition => HasCheckpoint ? _active.RespawnPosition : _start;

        private void HandleActivated(Checkpoint checkpoint)
        {
            _active = checkpoint;
            OnCheckpointReached?.Invoke(checkpoint);
        }

        public void Reset()
        {
            if (_active != null) _active.ResetCheckpoint();
            _active = null;
        }
    }
}
