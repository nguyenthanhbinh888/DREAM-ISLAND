using DreamIsland.Core;
using UnityEngine;

namespace DreamIsland.Audio
{
    /// <summary>
    /// Audio bus manager separating Music, Ambience, and SFX channels synced live with SettingsService.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        [SerializeField] private AudioCatalogDefinition m_Catalog;
        [SerializeField] private AudioSource m_BgmSource;
        [SerializeField] private AudioSource m_AmbienceSource;
        [SerializeField] private AudioSource m_SfxSource;

        private SettingsService _settingsService;

        public AudioCatalogDefinition Catalog => m_Catalog;
        public float CurrentMusicVolume => m_BgmSource != null ? m_BgmSource.volume : 0f;
        public float CurrentAmbienceVolume => m_AmbienceSource != null ? m_AmbienceSource.volume : 0f;
        public float CurrentSfxVolume => m_SfxSource != null ? m_SfxSource.volume : 0f;
        public SoundCueId LastPlayedSfx { get; private set; }
        public int PlaySfxCount { get; private set; }

        public void Configure(
            AudioCatalogDefinition catalog,
            AudioSource bgmSource,
            AudioSource ambienceSource,
            AudioSource sfxSource)
        {
            m_Catalog = catalog;
            m_BgmSource = bgmSource;
            m_AmbienceSource = ambienceSource;
            m_SfxSource = sfxSource;
        }

        public void SetSettingsService(SettingsService settingsService)
        {
            if (_settingsService != null)
            {
                _settingsService.SettingsChanged -= OnSettingsChanged;
            }

            _settingsService = settingsService ?? SettingsService.Shared;

            if (isActiveAndEnabled && _settingsService != null)
            {
                _settingsService.SettingsChanged += OnSettingsChanged;
            }

            ApplyVolumes(_settingsService.Current);
        }

        private void Awake()
        {
            EnsureSources();
            if (_settingsService == null)
            {
                SetSettingsService(SettingsService.Shared);
            }
        }

        private void Start()
        {
            StartAmbientLoops();
        }

        private void OnEnable()
        {
            if (_settingsService != null)
            {
                _settingsService.SettingsChanged -= OnSettingsChanged;
                _settingsService.SettingsChanged += OnSettingsChanged;
                ApplyVolumes(_settingsService.Current);
            }
        }

        private void OnDisable()
        {
            if (_settingsService != null)
            {
                _settingsService.SettingsChanged -= OnSettingsChanged;
            }
        }

        public void StartAmbientLoops()
        {
            if (m_Catalog == null) return;

            if (m_BgmSource != null && m_Catalog.BgmMorning != null && m_BgmSource.clip != m_Catalog.BgmMorning)
            {
                m_BgmSource.clip = m_Catalog.BgmMorning;
                m_BgmSource.loop = true;
                if (!m_BgmSource.isPlaying) m_BgmSource.Play();
            }

            if (m_AmbienceSource != null && m_Catalog.AmbienceShore != null && m_AmbienceSource.clip != m_Catalog.AmbienceShore)
            {
                m_AmbienceSource.clip = m_Catalog.AmbienceShore;
                m_AmbienceSource.loop = true;
                if (!m_AmbienceSource.isPlaying) m_AmbienceSource.Play();
            }
        }

        public void PlaySfx(SoundCueId cueId)
        {
            LastPlayedSfx = cueId;
            PlaySfxCount++;

            if (m_SfxSource == null || m_Catalog == null) return;
            AudioClip clip = m_Catalog.ResolveCue(cueId);
            if (clip != null)
            {
                m_SfxSource.PlayOneShot(clip, CurrentSfxVolume);
            }
        }

        private void OnSettingsChanged(SettingsData data)
        {
            ApplyVolumes(data);
        }

        private void ApplyVolumes(SettingsData data)
        {
            if (data == null) return;

            float musicGain = Mathf.Clamp01(data.masterVolume) * Mathf.Clamp01(data.musicVolume);
            float sfxGain = Mathf.Clamp01(data.masterVolume) * Mathf.Clamp01(data.sfxVolume);

            if (m_BgmSource != null) m_BgmSource.volume = musicGain;
            if (m_AmbienceSource != null) m_AmbienceSource.volume = musicGain * 0.45f;
            if (m_SfxSource != null) m_SfxSource.volume = sfxGain;
        }

        private void EnsureSources()
        {
            if (m_BgmSource == null)
            {
                AudioSource[] existing = GetComponents<AudioSource>();
                if (existing.Length >= 3)
                {
                    m_BgmSource = existing[0];
                    m_AmbienceSource = existing[1];
                    m_SfxSource = existing[2];
                }
            }
        }
    }
}
