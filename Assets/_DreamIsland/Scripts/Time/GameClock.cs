using System;
using UnityEngine;

namespace DreamIsland.TimeSystem
{
    /// <summary>
    /// Pause-aware in-game day/time simulation independent of system clock.
    /// </summary>
    public sealed class GameClock
    {
        public int StartHour { get; }
        public int EndOfDayHour { get; }
        public float SecondsPerGameDay { get; }

        public int CurrentDay { get; private set; }
        public float CurrentHourFloat { get; private set; }

        public int DisplayHour => Mathf.Clamp(Mathf.FloorToInt(CurrentHourFloat), 0, 24);
        public int DisplayMinute
        {
            get
            {
                if (DisplayHour >= 24)
                {
                    return 0;
                }

                float frac = CurrentHourFloat - Mathf.Floor(CurrentHourFloat);
                return Mathf.Clamp(Mathf.FloorToInt(frac * 60f / 10f) * 10, 0, 50);
            }
        }

        public bool IsEndOfDay => CurrentHourFloat >= EndOfDayHour - 0.0001f;

        public event Action<int, int, int> TimeChanged;
        public event Action<int> DayStarted;

        public GameClock(
            int startDay = 1,
            float startHour = 6f,
            int endOfDayHour = 24,
            float secondsPerGameDay = 180f)
        {
            StartHour = Mathf.Clamp(Mathf.FloorToInt(startHour), 0, 23);
            EndOfDayHour = Mathf.Clamp(endOfDayHour, StartHour + 1, 24);
            SecondsPerGameDay = Mathf.Max(5f, secondsPerGameDay);
            CurrentDay = Mathf.Max(1, startDay);
            CurrentHourFloat = Mathf.Clamp(startHour, StartHour, EndOfDayHour);
        }

        public static GameClock FromConfig(GameClockConfig config)
        {
            return config != null
                ? new GameClock(1, config.StartHour, config.EndOfDayHour, config.SecondsPerGameDay)
                : new GameClock();
        }

        public void AdvanceSeconds(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || IsEndOfDay)
            {
                return;
            }

            float hoursPerDaySpan = EndOfDayHour - StartHour;
            float deltaHours = (deltaSeconds / SecondsPerGameDay) * hoursPerDaySpan;

            int prevHour = DisplayHour;
            int prevMin = DisplayMinute;

            CurrentHourFloat = Mathf.Min(EndOfDayHour, CurrentHourFloat + deltaHours);

            if (DisplayHour != prevHour || DisplayMinute != prevMin)
            {
                TimeChanged?.Invoke(CurrentDay, DisplayHour, DisplayMinute);
            }
        }

        public void SleepToNextDay()
        {
            CurrentDay += 1;
            CurrentHourFloat = StartHour;
            DayStarted?.Invoke(CurrentDay);
            TimeChanged?.Invoke(CurrentDay, DisplayHour, DisplayMinute);
        }

        public void LoadState(int day, float hourFloat)
        {
            CurrentDay = Mathf.Max(1, day);
            CurrentHourFloat = Mathf.Clamp(hourFloat, StartHour, EndOfDayHour);
            TimeChanged?.Invoke(CurrentDay, DisplayHour, DisplayMinute);
        }

        public string FormatDisplayText()
        {
            return $"Ngày {CurrentDay}  •  {DisplayHour:00}:{DisplayMinute:00}";
        }
    }
}
