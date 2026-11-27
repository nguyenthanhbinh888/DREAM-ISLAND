using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DreamIsland.TimeSystem
{
    /// <summary>
    /// Smoothly modulates URP Global Light 2D tint and intensity from cozy morning (06:00) through night (24:00).
    /// </summary>
    public sealed class DayNightLighting2D : MonoBehaviour
    {
        private static readonly Color MorningColor = new Color(1.00f, 0.94f, 0.86f, 1f);
        private static readonly Color MiddayColor = new Color(1.00f, 0.99f, 0.96f, 1f);
        private static readonly Color DuskColor = new Color(0.99f, 0.78f, 0.60f, 1f);
        private static readonly Color TwilightColor = new Color(0.58f, 0.64f, 0.84f, 1f);
        private static readonly Color NightColor = new Color(0.45f, 0.51f, 0.74f, 1f);

        [SerializeField] private Light2D m_GlobalLight;

        private GameClock _gameClock;

        public Color CurrentColor { get; private set; } = MiddayColor;
        public float CurrentIntensity { get; private set; } = 1.0f;

        public void Configure(Light2D globalLight)
        {
            m_GlobalLight = globalLight;
            RefreshLighting();
        }

        public void SetGameClock(GameClock clock)
        {
            Unbind();
            _gameClock = clock;
            Bind();
            RefreshLighting();
        }

        private void Awake()
        {
            if (m_GlobalLight == null)
            {
                m_GlobalLight = GetComponent<Light2D>();
            }
        }

        private void OnEnable()
        {
            Bind();
            RefreshLighting();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Update()
        {
            if (_gameClock != null)
            {
                RefreshLighting();
            }
        }

        public void RefreshLighting()
        {
            float hour = _gameClock != null ? _gameClock.CurrentHourFloat : 10f;
            EvaluateLighting(hour, out Color evaluatedColor, out float evaluatedIntensity);

            CurrentColor = evaluatedColor;
            CurrentIntensity = evaluatedIntensity;

            if (m_GlobalLight != null)
            {
                m_GlobalLight.color = evaluatedColor;
                m_GlobalLight.intensity = evaluatedIntensity;
            }
        }

        public static void EvaluateLighting(float hourFloat, out Color color, out float intensity)
        {
            float h = Mathf.Clamp(hourFloat, 6f, 24f);

            if (h < 10f)
            {
                float t = Mathf.InverseLerp(6f, 10f, h);
                color = Color.Lerp(MorningColor, MiddayColor, t);
                intensity = Mathf.Lerp(0.94f, 1.04f, t);
                return;
            }

            if (h < 15.5f)
            {
                color = MiddayColor;
                intensity = 1.04f;
                return;
            }

            if (h < 18.5f)
            {
                float t = Mathf.InverseLerp(15.5f, 18.5f, h);
                color = Color.Lerp(MiddayColor, DuskColor, t);
                intensity = Mathf.Lerp(1.04f, 0.85f, t);
                return;
            }

            if (h < 21f)
            {
                float t = Mathf.InverseLerp(18.5f, 21f, h);
                color = Color.Lerp(DuskColor, TwilightColor, t);
                intensity = Mathf.Lerp(0.85f, 0.62f, t);
                return;
            }

            float nightT = Mathf.InverseLerp(21f, 24f, h);
            color = Color.Lerp(TwilightColor, NightColor, nightT);
            intensity = Mathf.Lerp(0.62f, 0.52f, nightT);
        }

        private void Bind()
        {
            if (!isActiveAndEnabled || _gameClock == null)
            {
                return;
            }

            _gameClock.TimeChanged -= HandleTimeChanged;
            _gameClock.TimeChanged += HandleTimeChanged;
        }

        private void Unbind()
        {
            if (_gameClock != null)
            {
                _gameClock.TimeChanged -= HandleTimeChanged;
            }
        }

        private void HandleTimeChanged(int _, int __, int ___)
        {
            RefreshLighting();
        }
    }
}
