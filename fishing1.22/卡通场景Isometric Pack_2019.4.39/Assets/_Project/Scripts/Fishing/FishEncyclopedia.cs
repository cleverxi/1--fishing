using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberFishing.Fishing
{
    [Serializable]
    public sealed class EncyclopediaEntry
    {
        public string fishId;
        public int caughtCount;
        public float bestWeightKg;
        public float bestLengthCm;
    }

    [Serializable]
    public sealed class EncyclopediaSaveData
    {
        public EncyclopediaEntry[] entries;
    }

    public sealed class FishEncyclopedia : MonoBehaviour
    {
        private readonly Dictionary<string, EncyclopediaEntry> map = new Dictionary<string, EncyclopediaEntry>(StringComparer.Ordinal);

        public IReadOnlyCollection<EncyclopediaEntry> Entries => map.Values;

        public void RegisterCatch(string fishId, float weightKg, float lengthCm)
        {
            if (string.IsNullOrWhiteSpace(fishId)) return;

            if (!map.TryGetValue(fishId, out var entry))
            {
                entry = new EncyclopediaEntry { fishId = fishId };
                map.Add(fishId, entry);
            }

            entry.caughtCount += 1;
            entry.bestWeightKg = Mathf.Max(entry.bestWeightKg, weightKg);
            entry.bestLengthCm = Mathf.Max(entry.bestLengthCm, lengthCm);
        }

        public bool IsDiscovered(string fishId)
        {
            if (string.IsNullOrWhiteSpace(fishId)) return false;
            return map.ContainsKey(fishId);
        }

        public EncyclopediaSaveData CreateSaveData()
        {
            var list = new List<EncyclopediaEntry>(map.Values.Count);
            foreach (var e in map.Values)
            {
                list.Add(new EncyclopediaEntry
                {
                    fishId = e.fishId,
                    caughtCount = e.caughtCount,
                    bestWeightKg = e.bestWeightKg,
                    bestLengthCm = e.bestLengthCm
                });
            }
            return new EncyclopediaSaveData { entries = list.ToArray() };
        }

        public void ApplySaveData(EncyclopediaSaveData data)
        {
            map.Clear();
            if (data?.entries == null) return;

            foreach (var e in data.entries)
            {
                if (e == null || string.IsNullOrWhiteSpace(e.fishId)) continue;
                map[e.fishId] = e;
            }
        }
    }
}

