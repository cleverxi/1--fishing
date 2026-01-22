using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CyberFishing.InventorySystem
{
    public sealed class Inventory : MonoBehaviour
    {
        [Serializable]
        public sealed class StackChangedEvent : UnityEngine.Events.UnityEvent<string, int> { }

        [Serializable]
        public sealed class CoinsChangedEvent : UnityEngine.Events.UnityEvent<int> { }

        [SerializeField] private CurrencyWallet wallet = new CurrencyWallet();

        private readonly Dictionary<string, int> stacks = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, FishCatchRecord> fishRecords = new Dictionary<string, FishCatchRecord>(StringComparer.Ordinal);

        public StackChangedEvent OnStackChanged = new StackChangedEvent();
        public CoinsChangedEvent OnCoinsChanged = new CoinsChangedEvent();

        public int Coins => wallet.Coins;

        public IReadOnlyCollection<KeyValuePair<string, int>> Stacks => stacks;
        public IReadOnlyCollection<FishCatchRecord> FishRecords => fishRecords.Values;

        public void AddCoins(int amount)
        {
            wallet.Add(amount);
            OnCoinsChanged.Invoke(wallet.Coins);
        }

        public bool TrySpendCoins(int amount)
        {
            var ok = wallet.TrySpend(amount);
            if (ok) OnCoinsChanged.Invoke(wallet.Coins);
            return ok;
        }

        public void AddItem(string itemId, int count)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return;
            if (count <= 0) return;

            stacks.TryGetValue(itemId, out var current);
            var next = current + count;
            stacks[itemId] = next;
            OnStackChanged.Invoke(itemId, next);
        }

        public bool TryConsumeItem(string itemId, int count)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return false;
            if (count <= 0) return true;

            if (!stacks.TryGetValue(itemId, out var current)) return false;
            if (current < count) return false;

            var next = current - count;
            if (next <= 0) stacks.Remove(itemId);
            else stacks[itemId] = next;

            OnStackChanged.Invoke(itemId, next);
            return true;
        }

        public int GetCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return 0;
            return stacks.TryGetValue(itemId, out var current) ? current : 0;
        }

        public void RecordFishCatch(string fishId, float weightKg, float lengthCm, int value)
        {
            if (string.IsNullOrWhiteSpace(fishId)) return;

            if (!fishRecords.TryGetValue(fishId, out var record))
            {
                record = new FishCatchRecord { fishId = fishId };
                fishRecords.Add(fishId, record);
            }

            record.count += 1;
            record.totalValue += Mathf.Max(0, value);
            record.bestWeightKg = Mathf.Max(record.bestWeightKg, weightKg);
            record.bestLengthCm = Mathf.Max(record.bestLengthCm, lengthCm);
        }

        public int SellAllFish()
        {
            var total = fishRecords.Values.Sum(r => Mathf.Max(0, r.totalValue));
            fishRecords.Clear();
            AddCoins(total);
            return total;
        }

        public InventorySaveData CreateSaveData()
        {
            return new InventorySaveData
            {
                coins = wallet.Coins,
                stacks = stacks.Select(kv => new ItemStack(kv.Key, kv.Value)).ToArray(),
                fishRecords = fishRecords.Values.Select(r => new FishCatchRecord
                {
                    fishId = r.fishId,
                    count = r.count,
                    bestWeightKg = r.bestWeightKg,
                    bestLengthCm = r.bestLengthCm,
                    totalValue = r.totalValue
                }).ToArray()
            };
        }

        public void ApplySaveData(InventorySaveData data)
        {
            if (data == null) return;

            stacks.Clear();
            fishRecords.Clear();

            wallet = new CurrencyWallet();
            wallet.Add(Mathf.Max(0, data.coins));
            OnCoinsChanged.Invoke(wallet.Coins);

            if (data.stacks != null)
            {
                foreach (var s in data.stacks)
                {
                    if (s == null || string.IsNullOrWhiteSpace(s.itemId)) continue;
                    if (s.count <= 0) continue;
                    stacks[s.itemId] = s.count;
                    OnStackChanged.Invoke(s.itemId, s.count);
                }
            }

            if (data.fishRecords != null)
            {
                foreach (var r in data.fishRecords)
                {
                    if (r == null || string.IsNullOrWhiteSpace(r.fishId)) continue;
                    fishRecords[r.fishId] = r;
                }
            }
        }
    }
}

