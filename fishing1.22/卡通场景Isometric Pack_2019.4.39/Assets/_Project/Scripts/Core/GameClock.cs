using UnityEngine;

namespace CyberFishing.Core
{
    public sealed class GameClock : MonoBehaviour
    {
        [SerializeField] private float startHour = 8f;
        [SerializeField] private float minutesPerRealSecond = 10f;
        [SerializeField] private bool run = true;

        public float Hour { get; private set; }
        public int DayIndex { get; private set; }

        public bool Run
        {
            get => run;
            set => run = value;
        }

        private void Awake()
        {
            Hour = Mathf.Repeat(startHour, 24f);
        }

        private void Update()
        {
            if (!run) return;

            var deltaMinutes = minutesPerRealSecond * Time.deltaTime;
            var deltaHours = deltaMinutes / 60f;
            var newHour = Hour + deltaHours;

            if (newHour >= 24f)
            {
                var days = Mathf.FloorToInt(newHour / 24f);
                DayIndex += days;
                newHour = newHour - days * 24f;
            }

            Hour = newHour;
        }

        public void SetTime(float hour, int dayIndex)
        {
            Hour = Mathf.Repeat(hour, 24f);
            DayIndex = Mathf.Max(0, dayIndex);
        }
    }
}

