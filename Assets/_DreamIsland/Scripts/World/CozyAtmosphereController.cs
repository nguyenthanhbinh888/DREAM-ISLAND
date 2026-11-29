using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Player;
using DreamIsland.TimeSystem;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DreamIsland.World
{
    /// <summary>
    /// Coordinates cozy atmospheric details: Rain particles & cool rain tint, evening fireflies, and subtle walking footsteps.
    /// </summary>
    public sealed class CozyAtmosphereController : MonoBehaviour
    {
        private static readonly Color RainGlobalTint = new Color(0.80f, 0.88f, 0.98f, 1f);

        [SerializeField] private ParticleSystem m_RainParticles;
        [SerializeField] private ParticleSystem m_FireflyParticles;
        [SerializeField] private Light2D m_GlobalLight;
        [SerializeField] private float m_FootstepInterval = 0.36f;

        private WeatherService _weatherService;
        private GameClock _gameClock;
        private GameStateService _gameStateService;
        private PlayerMotor2D _playerMotor;
        private AudioService _audioService;
        private Transform _followTarget;
        private float _footstepAccum;

        public bool IsRainActive => m_RainParticles != null && m_RainParticles.isPlaying;
        public bool IsFirefliesActive => m_FireflyParticles != null && m_FireflyParticles.isPlaying;

        public void Configure(
            ParticleSystem rainParticles,
            ParticleSystem fireflyParticles,
            Light2D globalLight)
        {
            m_RainParticles = rainParticles;
            m_FireflyParticles = fireflyParticles;
            m_GlobalLight = globalLight;
            RefreshAtmosphereParticles();
        }

        public void SetDependencies(
            WeatherService weatherService,
            GameClock gameClock,
            GameStateService gameStateService,
            PlayerMotor2D playerMotor,
            AudioService audioService,
            Light2D globalLight = null)
        {
            Unbind();
            _weatherService = weatherService;
            _gameClock = gameClock;
            _gameStateService = gameStateService;
            _playerMotor = playerMotor;
            _audioService = audioService;
            _followTarget = playerMotor != null ? playerMotor.transform : null;
            if (globalLight != null) m_GlobalLight = globalLight;
            Bind();
            RefreshAtmosphereParticles();
        }

        private void OnEnable()
        {
            Bind();
            RefreshAtmosphereParticles();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Update()
        {
            if (_followTarget != null)
            {
                Vector3 pos = _followTarget.position;
                if (m_RainParticles != null)
                {
                    m_RainParticles.transform.position = new Vector3(pos.x, pos.y + 4.0f, 0f);
                }
                if (m_FireflyParticles != null)
                {
                    m_FireflyParticles.transform.position = new Vector3(pos.x, pos.y, 0f);
                }
            }

            StepFootsteps(Time.deltaTime);
            RefreshAtmosphereParticles();
        }

        private void LateUpdate()
        {
            // Gently tint global daylight when raining without mutating DayNightLighting2D curves
            if (m_GlobalLight != null && _weatherService != null && _weatherService.IsRainy)
            {
                m_GlobalLight.color = Color.Lerp(m_GlobalLight.color, m_GlobalLight.color * RainGlobalTint, 0.85f);
                m_GlobalLight.intensity *= 0.90f;
            }
        }

        private void StepFootsteps(float dt)
        {
            if (_playerMotor == null || _audioService == null)
            {
                _footstepAccum = 0f;
                return;
            }

            bool canWalk = _gameStateService == null || _gameStateService.IsGameplayInputAllowed;
            if (!canWalk || !_playerMotor.IsMoving)
            {
                _footstepAccum = 0f;
                return;
            }

            _footstepAccum += dt;
            if (_footstepAccum >= m_FootstepInterval)
            {
                _footstepAccum = 0f;
                _audioService.PlaySfx(SoundCueId.Footstep);
            }
        }

        public void RefreshAtmosphereParticles()
        {
            bool isRainy = _weatherService != null && _weatherService.IsRainy;
            float hour = _gameClock != null ? _gameClock.CurrentHourFloat : 9f;
            bool showFireflies = !isRainy && hour >= 18.5f;

            ToggleParticleSystem(m_RainParticles, isRainy);
            ToggleParticleSystem(m_FireflyParticles, showFireflies);
        }

        private static void ToggleParticleSystem(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            if (active && !ps.isPlaying)
            {
                ps.Play();
            }
            else if (!active && ps.isPlaying)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void Bind()
        {
            if (!isActiveAndEnabled) return;
            if (_weatherService != null)
            {
                _weatherService.WeatherChanged -= OnWeatherChanged;
                _weatherService.WeatherChanged += OnWeatherChanged;
            }
        }

        private void Unbind()
        {
            if (_weatherService != null)
            {
                _weatherService.WeatherChanged -= OnWeatherChanged;
            }
        }

        private void OnWeatherChanged(WeatherType _) => RefreshAtmosphereParticles();
    }
}
