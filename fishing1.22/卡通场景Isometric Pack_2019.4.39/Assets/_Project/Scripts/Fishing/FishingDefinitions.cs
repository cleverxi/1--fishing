using System;
using System.Collections.Generic;
using CyberFishing.Core;
using UnityEngine;

namespace CyberFishing.Fishing
{
    public enum BaitTag
    {
        None = 0,
        Worm = 1,
        Bread = 2,
        Minnow = 3,
        Shiny = 4
    }

    public enum FishTag
    {
        None = 0,
        River = 1,
        Lake = 2,
        Rare = 3,
        Trash = 4
    }

    public abstract class IdScriptableObject : ScriptableObject
    {
        [SerializeField] private string id;
        public string Id => id;

        public void EnsureId()
        {
            if (!string.IsNullOrWhiteSpace(id)) return;
            id = Guid.NewGuid().ToString("N");
        }
    }

    [CreateAssetMenu(menuName = "CyberFishing/Fishing/Fish Definition")]
    public sealed class FishDefinition : IdScriptableObject
    {
        public string displayName = "Fish";
        public FishTag[] tags;
        public int baseValue = 10;
        public float minWeightKg = 0.2f;
        public float maxWeightKg = 2.0f;
        public float minLengthCm = 15f;
        public float maxLengthCm = 60f;
        [Range(0.1f, 3f)] public float difficulty = 1f;
        [Range(1, 100)] public int rarityWeight = 50;
        public WeatherType[] preferredWeathers;
        public Vector2 preferredTimeRange = new Vector2(6f, 18f);
        public BaitTag preferredBait = BaitTag.None;
    }

    [CreateAssetMenu(menuName = "CyberFishing/Fishing/Rod Definition")]
    public sealed class RodDefinition : IdScriptableObject
    {
        public string displayName = "Rod";
        [Range(0.2f, 5f)] public float reelPower = 1f;
        [Range(0.2f, 5f)] public float control = 1f;
        [Range(1f, 100f)] public float lineStrength = 35f;
        public int price = 80;
    }

    [CreateAssetMenu(menuName = "CyberFishing/Fishing/Bait Definition")]
    public sealed class BaitDefinition : IdScriptableObject
    {
        public string displayName = "Bait";
        public BaitTag tag = BaitTag.Worm;
        [Range(0.2f, 5f)] public float biteRateMultiplier = 1f;
        public int price = 5;
        public string inventoryItemId;
    }

    [Serializable]
    public sealed class FishEntry
    {
        public FishDefinition fish;
        [Range(1, 100)] public int weight = 10;
    }

    [CreateAssetMenu(menuName = "CyberFishing/Fishing/Fishing Spot Definition")]
    public sealed class FishingSpotDefinition : IdScriptableObject
    {
        public string displayName = "Spot";
        public List<FishEntry> fish = new List<FishEntry>();
        public WeatherType[] allowedWeathers;
        public Vector2 allowedTimeRange = new Vector2(0f, 24f);
    }

    public static class FishingRules
    {
        public static bool IsTimeAllowed(Vector2 range, float hour)
        {
            var start = Mathf.Repeat(range.x, 24f);
            var end = Mathf.Repeat(range.y, 24f);
            hour = Mathf.Repeat(hour, 24f);
            if (Mathf.Approximately(start, end)) return true;
            if (start < end) return hour >= start && hour <= end;
            return hour >= start || hour <= end;
        }

        public static bool IsWeatherAllowed(WeatherType[] allowed, WeatherType current)
        {
            if (allowed == null || allowed.Length == 0) return true;
            for (var i = 0; i < allowed.Length; i++)
            {
                if (allowed[i] == current) return true;
            }
            return false;
        }

        public static float WeatherPreferenceBonus(WeatherType[] preferred, WeatherType current)
        {
            if (preferred == null || preferred.Length == 0) return 1f;
            for (var i = 0; i < preferred.Length; i++)
            {
                if (preferred[i] == current) return 1.25f;
            }
            return 0.9f;
        }

        public static float TimePreferenceBonus(Vector2 preferredRange, float hour)
        {
            return IsTimeAllowed(preferredRange, hour) ? 1.15f : 0.95f;
        }

        public static float BaitPreferenceBonus(BaitTag preferred, BaitTag used)
        {
            if (preferred == BaitTag.None) return 1f;
            return preferred == used ? 1.35f : 0.9f;
        }
    }
}

