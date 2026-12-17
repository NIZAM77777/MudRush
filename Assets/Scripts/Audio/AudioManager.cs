using System.Collections;
using System.Collections.Generic;
using MudRider.Save;
using UnityEngine;

namespace MudRider.Audio
{
    /// <summary>
    /// Central audio playback: cross-faded music, a pooled set of one-shot sources, and repeat
    /// suppression so rapid identical sounds don't stack. Volumes come from SettingsManager.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private int sfxPoolSize = 10;
        [SerializeField] private float musicFadeTime = 0.8f;
        [SerializeField] private float repeatSuppressionSeconds = 0.05f;

        private SettingsManager _settings;
        private AudioLibrary _library;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioSource _activeMusic;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private readonly Dictionary<AudioClip, float> _lastPlayTime = new Dictionary<AudioClip, float>();
        private Coroutine _musicFade;
        private float _musicBaseVolume = 1f;

        public AudioLibrary Library => _library;
        public float SfxVolume => _settings != null ? _settings.SfxVolume : 1f;
        public float MusicVolume => _settings != null ? _settings.MusicVolume : 1f;

        public void Initialize(SettingsManager settings, AudioLibrary library)
        {
            _settings = settings;
            _library = library;

            if (_musicA == null)
            {
                _musicA = CreateSource("MusicA", true);
                _musicB = CreateSource("MusicB", true);
                _activeMusic = _musicA;
                for (int i = 0; i < sfxPoolSize; i++)
                {
                    _sfxPool.Add(CreateSource("Sfx" + i, false));
                }
            }

            _settings.OnSettingsChanged -= ApplyVolumes;
            _settings.OnSettingsChanged += ApplyVolumes;
            ApplyVolumes();
        }

        private AudioSource CreateSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        private void ApplyVolumes()
        {
            if (_activeMusic != null && _musicFade == null)
            {
                _activeMusic.volume = MusicVolume * _musicBaseVolume;
            }
        }

        // ---------- Music ----------

        public void PlayMusic(AudioClip clip, float baseVolume = 1f)
        {
            if (clip == null)
            {
                StopMusic();
                return;
            }

            if (_activeMusic != null && _activeMusic.clip == clip && _activeMusic.isPlaying)
            {
                return;
            }

            _musicBaseVolume = baseVolume;
            var next = _activeMusic == _musicA ? _musicB : _musicA;
            next.clip = clip;
            next.volume = 0f;
            next.Play();

            if (_musicFade != null) StopCoroutine(_musicFade);
            _musicFade = StartCoroutine(CrossFade(_activeMusic, next));
            _activeMusic = next;
        }

        public void StopMusic()
        {
            if (_musicFade != null) StopCoroutine(_musicFade);
            _musicFade = StartCoroutine(CrossFade(_activeMusic, null));
        }

        private IEnumerator CrossFade(AudioSource from, AudioSource to)
        {
            float t = 0f;
            float fromStart = from != null ? from.volume : 0f;
            while (t < musicFadeTime)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / musicFadeTime);
                if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
                if (to != null) to.volume = Mathf.Lerp(0f, MusicVolume * _musicBaseVolume, k);
                yield return null;
            }

            if (from != null)
            {
                from.Stop();
                from.volume = 0f;
            }
            if (to != null) to.volume = MusicVolume * _musicBaseVolume;
            _musicFade = null;
        }

        // ---------- SFX ----------

        public AudioSource PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f, bool ignoreSuppression = false)
        {
            if (clip == null)
            {
                return null;
            }

            if (!ignoreSuppression)
            {
                if (_lastPlayTime.TryGetValue(clip, out float last) && Time.unscaledTime - last < repeatSuppressionSeconds)
                {
                    return null;
                }
                _lastPlayTime[clip] = Time.unscaledTime;
            }

            var source = GetFreeSource();
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume) * SfxVolume;
            source.pitch = pitch;
            source.loop = false;
            source.Play();
            return source;
        }

        public void PlaySfxVaried(AudioClip clip, float volume = 1f, float pitchJitter = 0.08f)
        {
            PlaySfx(clip, volume, 1f + Random.Range(-pitchJitter, pitchJitter));
        }

        /// <summary>Gets a dedicated looping source for continuous sounds (engine, rolling). Caller owns it.</summary>
        public AudioSource CreateLoopSource(string name, AudioClip clip, Transform parent)
        {
            var go = new GameObject("Loop_" + name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private AudioSource GetFreeSource()
        {
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (!_sfxPool[i].isPlaying)
                {
                    return _sfxPool[i];
                }
            }

            // All busy: steal the oldest (first) one.
            var stolen = _sfxPool[0];
            _sfxPool.RemoveAt(0);
            _sfxPool.Add(stolen);
            stolen.Stop();
            return stolen;
        }

        // ---------- Convenience ----------

        public void PlayClick() => PlaySfx(_library != null ? _library.buttonClick : null, 0.8f);
        public void PlayBack() => PlaySfx(_library != null ? _library.buttonBack : null, 0.8f);
        public void PlayError() => PlaySfx(_library != null ? _library.error : null, 0.8f);
        public void PlayPurchase() => PlaySfx(_library != null ? _library.purchase : null, 0.9f);
        public void PlayCoin() => PlaySfxVaried(_library != null ? _library.coinCollect : null, 0.7f, 0.12f);

        public void PlayMenuMusic() => PlayMusic(_library != null ? _library.menuMusic : null, 0.9f);
        public void PlayGameplayMusic(AudioClip overrideClip = null)
        {
            var clip = overrideClip != null ? overrideClip : (_library != null ? _library.gameplayMusic : null);
            PlayMusic(clip, 0.6f);
        }
    }
}
