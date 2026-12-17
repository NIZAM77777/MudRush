using MudRider.Bike;
using MudRider.Terrain;
using UnityEngine;

namespace MudRider.Effects
{
    /// <summary>
    /// Continuous bike effects: exhaust smoke, wheel dust/mud/sand/snow spray per surface, skid dust,
    /// plus bursts on landing and crash. Uses the level's particle pool for bursts and owns two
    /// looping emitters for the wheels.
    /// </summary>
    public class BikeEffectsController : MonoBehaviour
    {
        [SerializeField] private float maxWheelRate = 45f;

        private BikeController _bike;
        private TerrainEffectController _terrainEffects;
        private ParticleSystem _exhaust;
        private ParticleSystem _rearSpray;
        private ParticleSystem _frontSpray;
        private ParticleSystem.EmissionModule _rearEmission;
        private ParticleSystem.EmissionModule _frontEmission;
        private ParticleSystem.MainModule _rearMain;
        private ParticleSystem.MainModule _frontMain;
        private ParticleSystem.EmissionModule _exhaustEmission;
        private SurfaceType _rearSurface = SurfaceType.Dirt;
        private SurfaceType _frontSurface = SurfaceType.Dirt;

        public void Initialize(BikeController bike, TerrainEffectController terrainEffects, ParticleSystem exhaustPrefab, ParticleSystem sprayPrefab, Transform exhaustPoint)
        {
            _bike = bike;
            _terrainEffects = terrainEffects;

            if (exhaustPrefab != null)
            {
                _exhaust = Instantiate(exhaustPrefab, exhaustPoint != null ? exhaustPoint : bike.transform);
                _exhaust.transform.localPosition = Vector3.zero;
                _exhaustEmission = _exhaust.emission;
                _exhaust.Play();
            }

            if (sprayPrefab != null)
            {
                _rearSpray = Instantiate(sprayPrefab, bike.RearWheel.transform);
                _rearSpray.transform.localPosition = Vector3.zero;
                _rearSpray.transform.localRotation = Quaternion.identity;
                _rearEmission = _rearSpray.emission;
                _rearMain = _rearSpray.main;
                _rearSpray.Play();

                _frontSpray = Instantiate(sprayPrefab, bike.FrontWheel.transform);
                _frontSpray.transform.localPosition = Vector3.zero;
                _frontSpray.transform.localRotation = Quaternion.identity;
                _frontEmission = _frontSpray.emission;
                _frontMain = _frontSpray.main;
                _frontSpray.Play();
            }

            _bike.OnLand += HandleLand;
            _bike.OnCrashed += HandleCrash;
        }

        private void OnDestroy()
        {
            if (_bike == null) return;
            _bike.OnLand -= HandleLand;
            _bike.OnCrashed -= HandleCrash;
        }

        private void Update()
        {
            if (_bike == null) return;

            if (_exhaust != null)
            {
                _exhaustEmission.rateOverTime = _bike.IsActive ? Mathf.Lerp(6f, 40f, _bike.EngineLoad) : 2f;
            }

            UpdateWheelSpray(_bike.RearWheel, _rearSpray, ref _rearEmission, ref _rearMain, ref _rearSurface, true);
            UpdateWheelSpray(_bike.FrontWheel, _frontSpray, ref _frontEmission, ref _frontMain, ref _frontSurface, false);
        }

        private void UpdateWheelSpray(WheelController wheel, ParticleSystem system, ref ParticleSystem.EmissionModule emission,
            ref ParticleSystem.MainModule main, ref SurfaceType lastSurface, bool isDrive)
        {
            if (system == null || wheel == null) return;

            if (!wheel.IsGrounded || wheel.CurrentSurface == null)
            {
                emission.rateOverTime = 0f;
                return;
            }

            var surface = wheel.CurrentSurface;
            var def = surface.Definition;
            if (surface.Type != lastSurface)
            {
                lastSurface = surface.Type;
                if (def != null)
                {
                    main.startColor = def.particleColor;
                }
                // Keep spray on the gameplay plane, aimed backwards and up from the contact point.
                system.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            }

            float speedNorm = _bike.NormalizedSpeed;
            float slip = Mathf.Abs(wheel.SlipRatio);
            float baseRate = def != null ? def.particleRate : 20f;
            float rate = baseRate * Mathf.Clamp01(speedNorm * 0.8f + slip * (isDrive ? 1.6f : 0.6f));
            if (surface.Type == SurfaceType.Mud || surface.Type == SurfaceType.Water || surface.Type == SurfaceType.Snow || surface.Type == SurfaceType.Sand)
            {
                rate *= 1.4f;
            }
            if (!isDrive) rate *= 0.4f;
            if (_bike.BrakeInput > 0.5f && _bike.Speed > 3f) rate += baseRate * 0.8f;

            emission.rateOverTime = Mathf.Min(rate, maxWheelRate);

            // Throw particles backwards relative to travel direction.
            float dir = _bike.ForwardSpeed >= 0f ? 1f : -1f;
            var shape = system.shape;
            shape.rotation = new Vector3(0f, 0f, dir > 0f ? 150f : 30f);
        }

        private void HandleLand(float impact)
        {
            if (_terrainEffects == null) return;
            _terrainEffects.PlayLanding(_bike.RearWheel, impact);
            _terrainEffects.PlayLanding(_bike.FrontWheel, impact * 0.7f);
        }

        private void HandleCrash(CrashReason reason, Vector2 point)
        {
            if (_terrainEffects == null) return;
            _terrainEffects.PlayCrash(point);
            if (_exhaust != null) _exhaust.Stop();
        }
    }
}
