using UnityEngine;

namespace DreamIsland.TimeSystem
{
    /// <summary>
    /// Configurable parameters for the in-game clock independent of OS time.
    /// </summary>
    [CreateAssetMenu(fileName = "GameClockConfig", menuName = "Dream Island/Data/Game Clock Config")]
    public sealed class GameClockConfig : ScriptableObject
    {
        [SerializeField] private int m_StartHour = 6;
        [SerializeField] private int m_EndOfDayHour = 24;
        [SerializeField] private float m_SecondsPerGameDay = 180f;

        public int StartHour => Mathf.Clamp(m_StartHour, 0, 23);
        public int EndOfDayHour => Mathf.Clamp(m_EndOfDayHour, StartHour + 1, 24);
        public float SecondsPerGameDay => Mathf.Max(5f, m_SecondsPerGameDay);

        public void Configure(int startHour, int endOfDayHour, float secondsPerGameDay)
        {
            m_StartHour = Mathf.Clamp(startHour, 0, 23);
            m_EndOfDayHour = Mathf.Clamp(endOfDayHour, m_StartHour + 1, 24);
            m_SecondsPerGameDay = Mathf.Max(5f, secondsPerGameDay);
        }
    }
}
