using CyberFishing.Core;
using UnityEngine;

namespace CyberFishing.Interaction
{
    public sealed class SimplePickup : Interactable
    {
        public enum PickupType
        {
            Item = 0,
            Coins = 1
        }

        [SerializeField] private PickupType type;
        [SerializeField] private string itemId;
        [SerializeField] private int amount = 1;

        public void Initialize(PickupType type, string itemId, int amount)
        {
            this.type = type;
            this.itemId = itemId;
            this.amount = amount;
        }

        public override bool CanInteract(GameObject interactor)
        {
            return GameContext.IsReady && amount > 0;
        }

        public override void Interact(GameObject interactor)
        {
            if (!GameContext.IsReady) return;
            if (amount <= 0) return;

            if (type == PickupType.Coins) GameContext.Inventory.AddCoins(amount);
            else GameContext.Inventory.AddItem(itemId, amount);

            Destroy(gameObject);
        }
    }
}

