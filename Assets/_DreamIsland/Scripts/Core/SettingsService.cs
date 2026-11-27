using System;
using System.IO;
using UnityEngine;

namespace DreamIsland.Core
{
    public readonly struct ResolutionPreset
    {
        public int Width { get; }
        public int Height { get; }
        public string Label => $"{Width} x {Height}";

        public ResolutionPreset(int width, int height)
        {
            Width = width;
            Height = height;
        }
    }

    [Serializable]
    public sealed class SettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.70f;
        public float sfxVolume = 0.85f;
        public int resolutionIndex = 1; // 1920x1080 default
        public bool fullscreen = false;
    }

    public interface ISettingsRepository
    {
        string SettingsPath { get; }
        SettingsData Load();
        bool Save(SettingsData data);
    }

    public sealed class JsonSettingsRepository : ISettingsRepository
    {
        private const string FileName = "dream_island_settings.json";
        public string SettingsPath { get; }

        public JsonSettingsRepository(string customPath = null)
        {
            SettingsPath = string.IsNullOrWhiteSpace(customPath)
                ? Path.Combine(Application.persistentDataPath, FileName)
                : customPath;
        }

        public SettingsData Load()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    return new SettingsData();
                }

                string json = File.ReadAllText(SettingsPath);
                SettingsData parsed = JsonUtility.FromJson<SettingsData>(json);
                return parsed ?? new SettingsData();
            }
            catch
            {
                return new SettingsData();
            }
        }

        public bool Save(SettingsData data)
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data ?? new SettingsData(), true);
                File.WriteAllText(SettingsPath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Persistent audio & display settings orchestrator shared by MainMenu, Pause, SettingsPanel, and AudioService.
    /// </summary>
    public sealed class SettingsService
    {
        public static readonly ResolutionPreset[] ResolutionPresets =
        {
            new ResolutionPreset(1280, 720),
            new ResolutionPreset(1600, 900),
            new ResolutionPreset(1920, 1080)
        };

        private static SettingsService _shared;

        private readonly ISettingsRepository _repository;
        private readonly bool _applyUnitySystemCalls;

        public SettingsData Current { get; private set; }
        public float EffectiveMusicVolume => Mathf.Clamp01(Current.masterVolume) * Mathf.Clamp01(Current.musicVolume);
        public float EffectiveSfxVolume => Mathf.Clamp01(Current.masterVolume) * Mathf.Clamp01(Current.sfxVolume);

        public event Action<SettingsData> SettingsChanged;

        public static SettingsService Shared
        {
            get
            {
                if (_shared == null)
                {
                    _shared = new SettingsService(new JsonSettingsRepository(), applyUnitySystemCalls: !Application.isBatchMode);
                }
                return _shared;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _shared = null;
        }

        public static void SetSharedForTests(SettingsService service)
        {
            _shared = service;
        }

        public SettingsService(ISettingsRepository repository, bool applyUnitySystemCalls = true)
        {
            _repository = repository ?? new JsonSettingsRepository();
            _applyUnitySystemCalls = applyUnitySystemCalls;
            Current = Sanitize(_repository.Load());
            ApplyRuntimeAudio();
        }

        public void ApplyAudio(float master, float music, float sfx, bool persist = true)
        {
            Current.masterVolume = Mathf.Clamp01(master);
            Current.musicVolume = Mathf.Clamp01(music);
            Current.sfxVolume = Mathf.Clamp01(sfx);
            ApplyRuntimeAudio();
            if (persist) _repository.Save(Current);
            SettingsChanged?.Invoke(Current);
        }

        public void ApplyDisplay(int resolutionIndex, bool fullscreen, bool persist = true)
        {
            Current.resolutionIndex = Mathf.Clamp(resolutionIndex, 0, ResolutionPresets.Length - 1);
            Current.fullscreen = fullscreen;

            if (_applyUnitySystemCalls && !Application.isBatchMode)
            {
                ResolutionPreset preset = ResolutionPresets[Current.resolutionIndex];
                FullScreenMode mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                Screen.SetResolution(preset.Width, preset.Height, mode);
            }

            if (persist) _repository.Save(Current);
            SettingsChanged?.Invoke(Current);
        }

        public void ResetToDefaults(bool persist = true)
        {
            Current = new SettingsData();
            ApplyRuntimeAudio();
            ApplyDisplay(Current.resolutionIndex, Current.fullscreen, persist);
        }

        public ResolutionPreset GetCurrentResolution()
        {
            int idx = Mathf.Clamp(Current.resolutionIndex, 0, ResolutionPresets.Length - 1);
            return ResolutionPresets[idx];
        }

        public static ResolutionPreset GetPreset(int resolutionIndex)
        {
            int idx = Mathf.Clamp(resolutionIndex, 0, ResolutionPresets.Length - 1);
            return ResolutionPresets[idx];
        }

        public bool Persist()
        {
            return _repository.Save(Current);
        }

        private void ApplyRuntimeAudio()
        {
            if (_applyUnitySystemCalls)
            {
                AudioListener.volume = Mathf.Clamp01(Current.masterVolume);
            }
        }

        private static SettingsData Sanitize(SettingsData data)
        {
            if (data == null) return new SettingsData();
            return new SettingsData
            {
                masterVolume = Mathf.Clamp01(data.masterVolume),
                musicVolume = Mathf.Clamp01(data.musicVolume),
                sfxVolume = Mathf.Clamp01(data.sfxVolume),
                resolutionIndex = Mathf.Clamp(data.resolutionIndex, 0, ResolutionPresets.Length - 1),
                fullscreen = data.fullscreen
            };
        }
    }
}
