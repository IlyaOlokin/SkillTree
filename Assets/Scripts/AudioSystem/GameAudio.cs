using System.Collections.Generic;
using DG.Tweening;
using SaveSystem;
using UnityEngine;
using UnityEngine.Audio;
using Zenject;

namespace AudioSystem
{
    public sealed class GameAudio : MonoBehaviour
    {
        private const string MasterVolumeParameter = "MasterVolume";
        private const string SfxVolumeParameter = "SfxVolume";
        private const string MusicVolumeParameter = "MusicVolume";
        private const float DuckedCombatGain = 1f / 3f;

        [Header("Library")]
        [SerializeField] private AudioCueLibrary cueLibrary;

        [Header("Mixer")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup musicGroup;

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfx2DSource;
        [SerializeField] [Min(1)] private int sfxPoolSize = 12;
        [SerializeField] private bool dontDestroyOnLoad = true;

        private readonly Dictionary<string, AudioCueDefinition> _cues = new(System.StringComparer.Ordinal);
        private readonly Dictionary<string, float> _lastPlayTimes = new(System.StringComparer.Ordinal);
        private readonly Dictionary<string, AudioClip> _lastSfxClips = new(System.StringComparer.Ordinal);
        private readonly List<AudioSource> _sfxPool = new();
        private readonly Dictionary<AudioSource, float> _combatSourceVolumes = new();
        private readonly HashSet<object> _combatDuckOwners = new();
        private readonly System.Random _audioRandom = new();
        private LocalSettingsService _settingsService;
        private Tween _musicFadeTween;
        private Tween _combatDuckTween;
        private float _combatGain = 1f;
        private int _nextPoolIndex;

        public static GameAudio Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        [Inject]
        private void Construct([InjectOptional] LocalSettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (dontDestroyOnLoad)
                DontDestroyOnLoad(gameObject);

            RebuildCueLookup();
            EnsureSources();
            ApplySavedVolumes();
        }

        private void OnDisable()
        {
            _combatDuckTween?.Kill();
            _combatDuckTween = null;
            ApplyCombatGain(_combatDuckOwners.Count > 0 ? DuckedCombatGain : 1f);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            _musicFadeTween?.Kill();
        }

        public void PlaySfx(string cueId) => PlaySfxInternal(cueId, null, null);

        public void PlaySfxAt(string cueId, Vector3 position) => PlaySfxInternal(cueId, position, null);

        public void PlaySfxAt(string cueId, Vector3 position, Camera view, float volumeScale = 1f,
            float horizontalOffscreenFalloff = 0f)
        {
            if (view == null)
                PlaySfx(cueId);
            else
                PlaySfxInternal(cueId, position, view, volumeScale, horizontalOffscreenFalloff);
        }

        private void PlaySfxInternal(string cueId, Vector3? position, Camera view, float volumeScale = 1f,
            float horizontalOffscreenFalloff = 0f)
        {
            if (!TryGetCue(cueId, AudioBus.Sfx, out AudioCueDefinition cue))
                return;

            AudioClip previousClip = null;
            if (cue.AvoidImmediateRepeat)
                _lastSfxClips.TryGetValue(cueId, out previousClip);

            AudioClip clip = cue.GetRandomClip(_audioRandom, previousClip);
            if (clip == null)
                return;

            AudioSource source = position.HasValue ? GetPooledSfxSource() : Get2DSfxSource();
            ConfigureSfxSource(source, cue, position, view, horizontalOffscreenFalloff);
            source.clip = clip;
            source.volume *= Mathf.Clamp01(volumeScale);
            TrackSfxVolume(source, cue);
            source.Play();
            _lastPlayTimes[cueId] = Time.unscaledTime;
            if (cue.AvoidImmediateRepeat)
                _lastSfxClips[cueId] = clip;
            LogPlayback(cue, clip);
        }

        internal AudioSource PlaySfxLoopAt(string cueId, Vector3 position, Camera view)
        {
            if (!TryGetCue(cueId, AudioBus.Sfx, out AudioCueDefinition cue))
                return null;

            AudioClip clip = cue.GetRandomClip(_audioRandom);
            if (clip == null)
                return null;

            AudioSource source = GetPooledSfxSource();
            ConfigureSfxSource(source, cue, view != null ? position : (Vector3?)null, view, 0f);
            source.clip = clip;
            source.loop = true;
            TrackSfxVolume(source, cue);
            source.Play();
            LogPlayback(cue, clip);
            return source;
        }

        internal static void StopSfxLoop(ref AudioSource source)
        {
            if (source != null)
            {
                source.Stop();
                source.clip = null;
                source.loop = false;
            }

            source = null;
        }

        internal void SetCombatDucked(object owner, bool ducked)
        {
            bool wasDucked = _combatDuckOwners.Count > 0;
            if (ducked)
                _combatDuckOwners.Add(owner);
            else
                _combatDuckOwners.Remove(owner);

            bool isDucked = _combatDuckOwners.Count > 0;
            if (wasDucked == isDucked)
                return;

            _combatDuckTween?.Kill();
            _combatDuckTween = null;
            float targetGain = isDucked ? DuckedCombatGain : 1f;
            if (!isActiveAndEnabled)
            {
                ApplyCombatGain(targetGain);
                return;
            }

            _combatDuckTween = DOTween.To(() => _combatGain, ApplyCombatGain, targetGain, isDucked ? .06f : .2f)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
        }

        private void TrackSfxVolume(AudioSource source, AudioCueDefinition cue)
        {
            if (!cue.Id.StartsWith("combat.", System.StringComparison.Ordinal))
            {
                _combatSourceVolumes.Remove(source);
                return;
            }

            // Preserve cue and viewport gain as the baseline for both fades.
            _combatSourceVolumes[source] = source.volume;
            source.volume *= _combatGain;
        }

        private void ApplyCombatGain(float gain)
        {
            _combatGain = gain;
            foreach (KeyValuePair<AudioSource, float> entry in _combatSourceVolumes)
            {
                AudioSource source = entry.Key;
                if (source != null)
                    source.volume = entry.Value * gain;
            }
        }

        public void PlayMusic(string cueId, float fadeDuration = 0.5f)
        {
            if (!TryGetCue(cueId, AudioBus.Music, out AudioCueDefinition cue))
                return;

            AudioClip clip = cue.GetRandomClip(_audioRandom);
            if (clip == null || musicSource == null)
                return;

            _lastPlayTimes[cueId] = Time.unscaledTime;
            _musicFadeTween?.Kill();

            if (musicSource.clip == clip && musicSource.isPlaying)
                return;

            if (fadeDuration <= 0f || !musicSource.isPlaying)
            {
                StartMusicClip(clip, cue);
                return;
            }

            _musicFadeTween = musicSource
                .DOFade(0f, fadeDuration)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    StartMusicClip(clip, cue);
                    _musicFadeTween = musicSource.DOFade(cue.Volume, fadeDuration).SetUpdate(true);
                });
        }

        public void StopMusic(float fadeDuration = 0.5f)
        {
            if (musicSource == null)
                return;

            _musicFadeTween?.Kill();

            if (fadeDuration <= 0f)
            {
                musicSource.Stop();
                musicSource.clip = null;
                return;
            }

            _musicFadeTween = musicSource
                .DOFade(0f, fadeDuration)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    musicSource.Stop();
                    musicSource.clip = null;
                });
        }

        public void SetMasterVolume(float volume)
        {
            SetVolume(MasterVolumeParameter, volume);
            if (_settingsService?.Current != null)
                _settingsService.Current.masterVolume = Mathf.Clamp01(volume);
        }

        public void SetSfxVolume(float volume)
        {
            SetVolume(SfxVolumeParameter, volume);
            if (_settingsService?.Current != null)
                _settingsService.Current.sfxVolume = Mathf.Clamp01(volume);
        }

        public void SetMusicVolume(float volume)
        {
            SetVolume(MusicVolumeParameter, volume);
            if (_settingsService?.Current != null)
                _settingsService.Current.musicVolume = Mathf.Clamp01(volume);
        }

        public void SaveVolumes()
        {
            _settingsService?.Save();
        }

        private bool TryGetCue(string cueId, AudioBus expectedBus, out AudioCueDefinition cue)
        {
            cue = null;

            if (string.IsNullOrWhiteSpace(cueId) || !_cues.TryGetValue(cueId, out cue))
                return false;

            if (cue.Bus != expectedBus)
                return false;

            if (cue.MinimumInterval > 0f
                && _lastPlayTimes.TryGetValue(cueId, out float lastPlayTime)
                && Time.unscaledTime - lastPlayTime < cue.MinimumInterval)
            {
                return false;
            }

            return true;
        }

        private void RebuildCueLookup()
        {
            _cues.Clear();

            if (cueLibrary == null)
                return;

            foreach (AudioCueDefinition cue in cueLibrary.Cues)
            {
                if (cue == null || string.IsNullOrWhiteSpace(cue.Id))
                    continue;

                _cues[cue.Id] = cue;
            }
        }

        private void EnsureSources()
        {
            musicSource = EnsureSource(musicSource, "MusicSource", musicGroup, false);
            sfx2DSource = EnsureSource(sfx2DSource, "Sfx2DSource", sfxGroup, false);

            while (_sfxPool.Count < sfxPoolSize)
            {
                AudioSource source = EnsureSource(null, $"SfxSource_{_sfxPool.Count:00}", sfxGroup, false);
                _sfxPool.Add(source);
            }
        }

        private AudioSource EnsureSource(AudioSource source, string objectName, AudioMixerGroup mixerGroup, bool spatial)
        {
            if (source == null)
            {
                GameObject sourceObject = new(objectName);
                sourceObject.transform.SetParent(transform);
                sourceObject.transform.localPosition = Vector3.zero;
                source = sourceObject.AddComponent<AudioSource>();
            }

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.outputAudioMixerGroup = mixerGroup;
            return source;
        }

        private AudioSource Get2DSfxSource()
        {
            if (sfx2DSource != null && !sfx2DSource.isPlaying)
                return sfx2DSource;

            return GetPooledSfxSource();
        }

        private AudioSource GetPooledSfxSource()
        {
            if (_sfxPool.Count == 0)
            {
                AudioSource source = EnsureSource(null, "SfxSource_Runtime", sfxGroup, false);
                _sfxPool.Add(source);
                return source;
            }

            int startIndex = _nextPoolIndex;
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                int index = (startIndex + i) % _sfxPool.Count;
                AudioSource source = _sfxPool[index];

                if (source == null)
                {
                    source = EnsureSource(null, $"SfxSource_{index:00}", sfxGroup, false);
                    _sfxPool[index] = source;
                }

                if (source.loop || source.isPlaying)
                    continue;

                _nextPoolIndex = (index + 1) % _sfxPool.Count;
                return source;
            }

            AudioSource newSource = EnsureSource(null, $"SfxSource_{_sfxPool.Count:00}", sfxGroup, false);
            _sfxPool.Add(newSource);
            _nextPoolIndex = 0;
            return newSource;
        }

        private void ConfigureSfxSource(AudioSource source, AudioCueDefinition cue, Vector3? position, Camera view,
            float horizontalOffscreenFalloff)
        {
            source.Stop();
            source.clip = null;
            source.loop = false;
            source.outputAudioMixerGroup = sfxGroup;
            source.spatialBlend = 0f;
            source.panStereo = 0f;
            source.volume = cue.Volume;
            source.pitch = 1f + ((float)_audioRandom.NextDouble() * 2f - 1f) * cue.RandomPitchRange;

            if (!position.HasValue)
                return;

            source.transform.position = position.Value;
            if (view == null)
            {
                source.spatialBlend = cue.SpatialBlend;
                return;
            }

            (float pan, float gain) = CalculateViewMix(view, position.Value, cue.SpatialBlend, horizontalOffscreenFalloff);
            source.panStereo = pan;
            source.volume *= gain;
        }

        private static (float pan, float gain) CalculateViewMix(Camera view, Vector3 position, float strength,
            float horizontalOffscreenFalloff)
        {
            if (!view.isActiveAndEnabled || strength <= 0f)
                return (0f, 1f);

            strength = Mathf.Clamp01(strength * 1.25f);

            // Center each mix on the visible part of the camera's viewport.
            Rect viewport = view.rect;
            Vector2 visibleMin = Vector2.Max(Vector2.zero, viewport.min);
            Vector2 visibleMax = Vector2.Min(Vector2.one, viewport.max);
            Vector2 visibleSize = visibleMax - visibleMin;
            if (visibleSize.x <= 0f || visibleSize.y <= 0f)
                return (0f, 1f);

            Vector3 projected = view.WorldToViewportPoint(position);
            if (projected.z <= 0f)
                return (0f, 1f - strength);

            Vector2 screenPosition = viewport.min + Vector2.Scale(viewport.size, (Vector2)projected);
            Vector2 fromCenter = screenPosition - (visibleMin + visibleMax) * 0.5f;
            Vector2 offset = new Vector2(2f * fromCenter.x / visibleSize.x, 2f * fromCenter.y / visibleSize.y);
            float pan = Mathf.Clamp(offset.x, -1f, 1f) * strength;
            float gain = 1f - Mathf.Clamp01(offset.magnitude) * strength;
            if (horizontalOffscreenFalloff > 0f)
            {
                float widthsPastEdge = Mathf.Max(0f, Mathf.Abs(offset.x) - 1f) * 0.5f;
                gain /= 1f + widthsPastEdge * horizontalOffscreenFalloff;
            }
            return (pan, gain);
        }

        private void StartMusicClip(AudioClip clip, AudioCueDefinition cue)
        {
            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.pitch = 1f;
            musicSource.volume = cue.Volume;
            musicSource.outputAudioMixerGroup = musicGroup;
            musicSource.Play();
            LogPlayback(cue, clip);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogPlayback(AudioCueDefinition cue, AudioClip clip)
        {
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, this, "[Audio] {0} -> {1}", cue.Id, clip.name);
        }

        private void ApplySavedVolumes()
        {
            LocalSettingsSaveData settings = _settingsService?.Current;
            SetVolume(MasterVolumeParameter, settings?.masterVolume ?? 1f);
            SetVolume(SfxVolumeParameter, settings?.sfxVolume ?? 1f);
            SetVolume(MusicVolumeParameter, settings?.musicVolume ?? 1f);
        }

        private void SetVolume(string exposedParameter, float volume)
        {
            if (mixer == null)
                return;

            mixer.SetFloat(exposedParameter, LinearToDecibels(Mathf.Clamp01(volume)));
        }

        private static float LinearToDecibels(float volume)
        {
            return volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
        }
    }
}
