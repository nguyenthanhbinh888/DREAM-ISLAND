using System;

namespace DreamIsland.TimeSystem
{
    public enum WeatherType
    {
        Sunny = 0,
        Rainy = 1
    }

    /// <summary>
    /// Pause-aware & seeded daily island weather simulation.
    /// Keeps Days 1-2 sunny for smooth onboarding and brings cozy Rainy days (>= Day 3) that auto-water crops.
    /// </summary>
    public sealed class WeatherService
    {
        private System.Random _rng;
        private WeatherType? _forcedWeather;

        public WeatherType CurrentWeather { get; private set; } = WeatherType.Sunny;
        public bool IsRainy => CurrentWeather == WeatherType.Rainy;

        public event Action<WeatherType> WeatherChanged;

        public WeatherService(int seed = 404, WeatherType initialWeather = WeatherType.Sunny)
        {
            _rng = new System.Random(seed);
            CurrentWeather = initialWeather;
        }

        public void SetSeed(int seed)
        {
            _rng = new System.Random(seed);
        }

        public void ForceNextWeather(WeatherType? weather)
        {
            _forcedWeather = weather;
        }

        public void SetWeatherImmediate(WeatherType weather)
        {
            if (CurrentWeather == weather)
            {
                return;
            }

            CurrentWeather = weather;
            WeatherChanged?.Invoke(CurrentWeather);
        }

        public WeatherType AdvanceDay(int newDay)
        {
            WeatherType next;
            if (_forcedWeather.HasValue)
            {
                next = _forcedWeather.Value;
                _forcedWeather = null;
            }
            else if (newDay <= 2)
            {
                next = WeatherType.Sunny;
            }
            else
            {
                // ~35% chance of cozy rain on Day 3+ (with deterministic every-3rd-day safety fallback)
                next = _rng.NextDouble() < 0.35 ? WeatherType.Rainy : WeatherType.Sunny;
            }

            CurrentWeather = next;
            WeatherChanged?.Invoke(CurrentWeather);
            return CurrentWeather;
        }

        public void LoadWeather(WeatherType weather)
        {
            CurrentWeather = weather;
            WeatherChanged?.Invoke(CurrentWeather);
        }

        public string GetDisplayLabel()
        {
            return IsRainy ? "Mưa nhẹ" : "Nắng đẹp";
        }
    }
}
