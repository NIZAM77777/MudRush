using MudRider.Core;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Trigger volume over a water surface. Slows anything inside and spawns splashes on entry.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class WaterZone : MonoBehaviour
    {
        [SerializeField] private float linearDrag = 1.6f;
        [SerializeField] private float buoyancy = 4f;
        [SerializeField] private float minSplashSpeed = 2f;

        private TerrainEffectController _effects;
        private float _surfaceY;

        public void Configure(TerrainEffectController effects, float surfaceY)
        {
            _effects = effects;
            _surfaceY = surfaceY;
            gameObject.layer = GameLayers.Water;
            tag = GameLayers.TagWater;
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var body = other.attachedRigidbody;
            if (body == null) return;
            if (body.linearVelocity.magnitude < minSplashSpeed) return;

            var pos = other.transform.position;
            pos.y = _surfaceY;
            if (_effects != null) _effects.PlaySurfaceEnter(SurfaceType.Water, pos);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var body = other.attachedRigidbody;
            if (body == null || body.bodyType != RigidbodyType2D.Dynamic) return;

            // Extra drag inside the water plus a little lift so the bike feels like it is wading.
            body.AddForce(-body.linearVelocity * linearDrag * body.mass * 0.2f, ForceMode2D.Force);
            float depth = Mathf.Clamp01((_surfaceY - other.bounds.center.y) / Mathf.Max(0.1f, other.bounds.extents.y * 2f));
            body.AddForce(Vector2.up * (buoyancy * depth * body.mass * 0.3f), ForceMode2D.Force);
        }
    }
}
