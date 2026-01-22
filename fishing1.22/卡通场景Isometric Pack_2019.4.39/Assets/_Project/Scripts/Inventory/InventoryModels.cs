using System;
using UnityEngine;

namespace CyberFishing.InventorySystem
{
    [Serializable]
    public sealed class CurrencyWallet
    {
        [SerializeField] private int coins;
        public int Coins => coins;

        public void Add(int amount)
        {
            coins = Mathf.Max(0, coins + amount);
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0) return true;
            if (coins < amount) return false;
            coins -= amount;
            return true;
        }
    }

    [Serializable]
    public sealed class ItemStack
    {
        public string itemId;
        public int count;

        public ItemStack(string itemId, int count)
        {
            this.itemId = itemId;
            this.count = count;
        }
    }

    [Serializable]
    public sealed class FishCatchRecord
    {
        public string fishId;
        public int count;
        public float bestWeightKg;
        public float bestLengthCm;
        public int totalValue;
    }

    [Serializable]
    public sealed class InventorySaveData
    {
        public int coins;
        public ItemStack[] stacks;
        public FishCatchRecord[] fishRecords;
    }
}

