using System.Collections.Generic;
using UnityEngine;

namespace MudRider.Effects
{
    /// <summary>
    /// Pools one-shot particle prefabs by id. Keeps mobile allocations and instantiate spikes away
    /// from gameplay. Created by LevelManager and filled from the catalog's effect prefabs.
    /// </summary>
    public class ParticlePool : MonoBehaviour
    {
        private readonly Dictionary<string, Queue<ParticleSystem>> _pools = new Dictionary<string, Queue<ParticleSystem>>();
        private readonly Dictionary<string, ParticleSystem> _prefabs = new Dictionary<string, ParticleSystem>();
        private readonly List<ActiveParticle> _active = new List<ActiveParticle>();

        private struct ActiveParticle
        {
            public string id;
            public ParticleSystem system;
            public float returnAt;
        }

        public void Register(string id, ParticleSystem prefab, int prewarm = 4)
        {
            if (prefab == null || string.IsNullOrEmpty(id)) return;
            _prefabs[id] = prefab;
            if (!_pools.ContainsKey(id)) _pools[id] = new Queue<ParticleSystem>();
            for (int i = 0; i < prewarm; i++)
            {
                _pools[id].Enqueue(Create(id));
            }
        }

        private ParticleSystem Create(string id)
        {
            var instance = Instantiate(_prefabs[id], transform);
            instance.gameObject.SetActive(false);
            return instance;
        }

        public bool Has(string id) => _prefabs.ContainsKey(id);

        /// <summary>Plays a burst at a position. Returns the system so callers can tint it.</summary>
        public ParticleSystem Play(string id, Vector3 position, Quaternion rotation, Color? tint = null, float scale = 1f)
        {
            if (!_prefabs.ContainsKey(id)) return null;

            var queue = _pools[id];
            var system = queue.Count > 0 ? queue.Dequeue() : Create(id);
            system.transform.SetPositionAndRotation(position, rotation);
            system.transform.localScale = Vector3.one * scale;
            if (tint.HasValue)
            {
                var main = system.main;
                main.startColor = tint.Value;
            }
            system.gameObject.SetActive(true);
            system.Play(true);

            var main2 = system.main;
            float lifetime = main2.duration + main2.startLifetime.constantMax + 0.1f;
            _active.Add(new ActiveParticle { id = id, system = system, returnAt = Time.time + lifetime });
            return system;
        }

        private void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (Time.time >= _active[i].returnAt)
                {
                    var a = _active[i];
                    a.system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    a.system.gameObject.SetActive(false);
                    _pools[a.id].Enqueue(a.system);
                    _active.RemoveAt(i);
                }
            }
        }
    }
}
