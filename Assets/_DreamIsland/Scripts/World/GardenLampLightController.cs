using DreamIsland.TimeSystem;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DreamIsland.World
{
    /// <summary>
    /// Automatically illuminates a placed Garden Lamp's warm URP Point Light2D at dusk and night (>= 17:30).
    /// </summary>
    public sealed class GardenLampLightController : MonoBehaviour
    {
        private static GameClock s_GlobalClock;

        [SerializeField] private Light2D m_PointLight;
        [SerializeField] private float m_TurnOnHour = 17.5f;
        [SerializeField] private float m_MaxIntensity = 1.20f;

        private GameClock _boundClock;

        public bool IsLit => m_PointLight != null && m_PointLight.enabled && m_PointLight.intensity > 0.05f;

        public static void SetGlobalClock(GameClock clock)
        {
            s_GlobalClock = clock;
        }

        public void Configure(Light2D pointLight)
        {
            m_PointLight = pointLight;
            RefreshLight();
        }

        public void SetGameClock(GameClock clock)
        {
            _boundClock = clock;
            RefreshLight();
        }

        private void Awake()
        {
            if (m_PointLight == null)
            {
                m_PointLight = GetComponentInChildren<Light2D>(includeInactive: true);
            }
        }

        private void OnEnable() => RefreshLight();

        private void Update()
        {
            RefreshLight();
        }

        public void RefreshLight()
        {
            if (m_PointLight == null) return;

            GameClock clock = _boundClock != null ? _boundClock : s_GlobalClock;
            float hour = clock != null ? clock.CurrentHourFloat : 10f;
            bool shouldLight = hour >= m_TurnOnHour;

            if (!shouldLight)
            {
                m_PointLight.intensity = 0f;
                m_PointLight.enabled = false;
                return;
            }

            float ramp = Mathf.InverseLerp(m_TurnOnHour, m_TurnOnHour + 1.5f, hour);
            m_PointLight.enabled = true;
            m_PointLight.intensity = Mathf.Lerp(0.35f, m_MaxIntensity, ramp);
        }
    }
}
