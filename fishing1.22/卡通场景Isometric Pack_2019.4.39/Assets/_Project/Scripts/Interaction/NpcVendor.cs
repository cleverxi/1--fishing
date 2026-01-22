using System.Collections.Generic;
using CyberFishing.Core;
using CyberFishing.Fishing;
using UnityEngine;

namespace CyberFishing.Interaction
{
    public sealed class NpcVendor : Interactable
    {
        [SerializeField] private List<RodDefinition> rods = new List<RodDefinition>();
        [SerializeField] private List<BaitDefinition> baits = new List<BaitDefinition>();

        public IReadOnlyList<RodDefinition> Rods => rods;
        public IReadOnlyList<BaitDefinition> Baits => baits;

        public bool IsOpen { get; private set; }

        public void SetCatalog(List<RodDefinition> rods, List<BaitDefinition> baits)
        {
            this.rods = rods != null ? rods : new List<RodDefinition>();
            this.baits = baits != null ? baits : new List<BaitDefinition>();
        }

        private void Start()
        {
            foreach (var r in rods)
            {
                if (r == null) continue;
                r.EnsureId();
            }
            foreach (var b in baits)
            {
                if (b == null) continue;
                b.EnsureId();
            }
        }

        public override bool CanInteract(GameObject interactor)
        {
            return GameContext.IsReady;
        }

        public override void Interact(GameObject interactor)
        {
            IsOpen = !IsOpen;
        }

        public void Close()
        {
            IsOpen = false;
        }

        public bool TryBuyRod(RodDefinition rod)
        {
            if (!GameContext.IsReady) return false;
            if (rod == null) return false;
            if (!GameContext.Inventory.TrySpendCoins(Mathf.Max(0, rod.price))) return false;
            return true;
        }

        public bool TryBuyBait(BaitDefinition bait, int count)
        {
            if (!GameContext.IsReady) return false;
            if (bait == null) return false;
            count = Mathf.Max(1, count);
            var price = Mathf.Max(0, bait.price) * count;
            if (!GameContext.Inventory.TrySpendCoins(price)) return false;
            var itemId = string.IsNullOrWhiteSpace(bait.inventoryItemId) ? bait.Id : bait.inventoryItemId;
            GameContext.Inventory.AddItem(itemId, count);
            return true;
        }

        public int SellAllFish()
        {
            if (!GameContext.IsReady) return 0;
            var earned = GameContext.Inventory.SellAllFish();
            if (earned > 0) GameContext.QuestSystem.NotifyCoinsEarned(earned);
            return earned;
        }
    }
}

