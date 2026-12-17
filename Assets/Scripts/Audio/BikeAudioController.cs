using MudRider.Bike;
using MudRider.Core;
using MudRider.Terrain;
using UnityEngine;

namespace MudRider.Audio
{
    /// <summary>
    /// Engine loop with pitch following load, wheel rolling loop, and one-shots for jump, landing,
    /// brakes, splashes and crash.
    /// </summary>
    public class BikeAudioController : MonoBehaviour
    {
        [SerializeField] private float idlePitch = 0.75f;
        [SerializeField] private float maxPitch = 1.9f;
        [SerializeField] private float pitchSmoothing = 5f;
        [SerializeField] private float engineVolume = 0.55f;
        [SerializeField] private float rollVolume = 0.35f;

        private BikeController _bike;
        private AudioManager _audio;
        private AudioSource _engine;
        private AudioSource _roll;
        private AudioSource _brake;
        private float _pitch;
        private SurfaceType _lastSurface = SurfaceType.Dirt;
        private float _lastSurfaceSoundTime;

        public void Initialize(BikeController bike)
        {
            _bike = bike;
            _audio = GameServices.Get<AudioManager>();
            var lib = _audio != null ? _audio.Library : null;
            if (_audio == null || lib == null) return;

            _engine = _audio.CreateLoopSource("Engine", lib.engineLoop, transform);
            _roll = _audio.CreateLoopSource("Roll", lib.wheelRollLoop, transform);
            _brake = _audio.CreateLoopSource("Brake", lib.brakeSqueal, transform);
            _engine.Play();
            _roll.Play();
            _brake.Play();
            _pitch = idlePitch;

            _bike.OnJump += HandleJump;
            _bike.OnLand += HandleLand;
            _bike.OnCrashed += HandleCrash;
        }

        private void OnDestroy()
        {
            if (_bike == null) return;
            _bike.OnJump -= HandleJump;
            _bike.OnLand -= HandleLand;
            _bike.OnCrashed -= HandleCrash;
        }

        private void Update()
        {
            if (_bike == null || _audio == null || _engine == null) return;

            float sfx = _audio.SfxVolume;
            bool alive = _bike.IsActive;

            float targetPitch = alive ? Mathf.Lerp(idlePitch, maxPitch, _bike.EngineLoad) : idlePitch * 0.8f;
            // Free-revving in the air sounds higher.
            if (alive && !_bike.IsGrounded && _bike.Throttle > 0.5f) targetPitch += 0.25f;
            _pitch = Mathf.Lerp(_pitch, targetPitch, Time.deltaTime * pitchSmoothing);
            _engine.pitch = _pitch;
            _engine.volume = (alive ? engineVolume : engineVolume * 0.4f) * sfx;

            float speedNorm = _bike.NormalizedSpeed;
            _roll.volume = (_bike.IsGrounded ? speedNorm * rollVolume : 0f) * sfx;
            _roll.pitch = 0.8f + speedNorm * 0.6f;

            bool braking = alive && _bike.BrakeInput > 0.5f && _bike.IsGrounded && _bike.Speed > 3f;
            _brake.volume = Mathf.Lerp(_brake.volume, braking ? 0.35f * sfx : 0f, Time.deltaTime * 10f);

            // Surface change sounds (mud / water entry).
            var surface = _bike.RearWheel.CurrentSurfaceType;
            if (surface != _lastSurface && _bike.IsGrounded && Time.time - _lastSurfaceSoundTime > 0.5f)
            {
                var lib = _audio.Library;
                if (surface == SurfaceType.Mud) _audio.PlaySfxVaried(lib.mudSplash, 0.5f);
                else if (surface == SurfaceType.Water) _audio.PlaySfxVaried(lib.waterSplash, 0.7f);
                else if (surface == SurfaceType.Wood) _audio.PlaySfxVaried(lib.woodCreak, 0.4f);
                _lastSurfaceSoundTime = Time.time;
                _lastSurface = surface;
            }
        }

        private void HandleJump()
        {
            _audio.PlaySfxVaried(_audio.Library.jump, 0.45f);
        }

        private void HandleLand(float impact)
        {
            _audio.PlaySfx(_audio.Library.landing, Mathf.Clamp(0.3f + impact * 0.6f, 0.3f, 1f), 1f - impact * 0.2f);
            if (impact > 0.6f) _audio.PlaySfx(_audio.Library.suspensionThud, 0.6f);
        }

        private void HandleCrash(CrashReason reason, Vector2 point)
        {
            _audio.PlaySfx(_audio.Library.crash, 1f, 1f, true);
        }
    }
}
