using MudRider.Bike;
using MudRider.Effects;
using MudRider.World;
using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Plays surface-dependent burst effects (landing dust, mud splat, water splash, crash puff)
    /// from the shared particle pool. Effect ids: "dust", "mud", "splash", "crash", "coin", "sparkle".
    /// </summary>
    public class TerrainEffectController : MonoBehaviour
    {
        private ParticlePool _pool;
        private GameCatalog _catalog;

        public void Initialize(ParticlePool pool, GameCatalog catalog)
        {
            _pool = pool;
            _catalog = catalog;
        }

        public void PlayLanding(WheelController wheel, float impact)
        {
            if (_pool == null || wheel == null) return;
            var def = wheel.CurrentSurface != null ? wheel.CurrentSurface.Definition : _catalog.GetSurface(SurfaceType.Dirt);
            string effect = def != null ? def.particleEffectId : "dust";
            Color color = def != null ? def.particleColor : new Color(0.5f, 0.4f, 0.3f);
            float scale = Mathf.Lerp(0.7f, 1.6f, Mathf.Clamp01(impact));
            Vector3 pos = wheel.transform.position - Vector3.up * wheel.Radius * 0.8f;
            _pool.Play(effect, pos, Quaternion.identity, color, scale);
        }

        public void PlaySurfaceEnter(SurfaceType type, Vector3 position)
        {
            if (_pool == null) return;
            var def = _catalog.GetSurface(type);
            if (def == null) return;
            string effect = type == SurfaceType.Water ? "splash" : def.particleEffectId;
            _pool.Play(effect, position, Quaternion.identity, def.particleColor, type == SurfaceType.Water ? 1.4f : 1f);
        }

        public void PlayCrash(Vector3 position)
        {
            if (_pool == null) return;
            _pool.Play("crash", position, Quaternion.identity, null, 1.2f);
        }

        public void PlayCoin(Vector3 position)
        {
            if (_pool == null) return;
            _pool.Play("coin", position, Quaternion.identity, null, 1f);
        }

        public void PlaySparkle(Vector3 position)
        {
            if (_pool == null) return;
            _pool.Play("sparkle", position, Quaternion.identity, null, 1f);
        }
    }
}
