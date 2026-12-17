using System;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// A collectible coin. Spins, bobs, and reports to the CollectibleManager when the bike touches it.
    /// </summary>
    public class Coin : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 160f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private Transform visual;

        private Vector3 _basePosition;
        private float _phase;
        private bool _collected;
        private CollectibleManager _manager;

        public bool IsCollected => _collected;
        public event Action<Coin> OnCollected;

        private void Awake()
        {
            gameObject.layer = GameLayers.Collectible;
            tag = GameLayers.TagCoin;
            var col = GetComponent<Collider2D>();
            if (col == null)
            {
                var circle = gameObject.AddComponent<CircleCollider2D>();
                circle.radius = 0.55f;
                col = circle;
            }
            col.isTrigger = true;
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        }

        private void Start()
        {
            _basePosition = transform.position;
            _phase = UnityEngine.Random.value * Mathf.PI * 2f;
        }

        public void Register(CollectibleManager manager)
        {
            _manager = manager;
        }

        private void Update()
        {
            if (_collected) return;
            float t = Time.time * bobSpeed + _phase;
            transform.position = _basePosition + Vector3.up * (Mathf.Sin(t) * bobAmplitude);
            if (visual != null)
            {
                visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            int layer = other.gameObject.layer;
            if (layer != GameLayers.BikeChassis && layer != GameLayers.Wheel && layer != GameLayers.Rider) return;
            Collect();
        }

        private void Collect()
        {
            _collected = true;
            OnCollected?.Invoke(this);
            if (_manager != null) _manager.NotifyCollected(this);
            gameObject.SetActive(false);
        }

        public void ResetCoin()
        {
            _collected = false;
            transform.position = _basePosition;
            gameObject.SetActive(true);
        }
    }
}
