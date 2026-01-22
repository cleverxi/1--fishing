using UnityEngine;

namespace CyberFishing.Core
{
    public enum WeatherType
    {
        Clear = 0,
        Rain = 1,
        Windy = 2,
        Foggy = 3
    }

    public sealed class WeatherSystem : MonoBehaviour
    {
        [SerializeField] private WeatherType startWeather = WeatherType.Clear;
        [SerializeField] private float changeIntervalMinutes = 8f;
        [SerializeField] private bool autoChange = true;

        public WeatherType Current { get; private set; }

        private float timer;

        public bool AutoChange
        {
            get => autoChange;
            set => autoChange = value;
        }

        private void Awake()
        {
            Current = startWeather;
        }

        private void Update()
        {
            if (!autoChange) return;
            timer += Time.deltaTime;
            if (timer < changeIntervalMinutes * 60f) return;
            timer = 0f;
            Cycle();
        }

        public void SetWeather(WeatherType weather)
        {
            Current = weather;
        }

        public void Cycle()
        {
            var next = (WeatherType)Random.Range(0, 4);
            Current = next;
        }
    }
}

