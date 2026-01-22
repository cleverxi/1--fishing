using CyberFishing.Core;
using CyberFishing.Interaction;
using UnityEngine;

namespace CyberFishing.Fishing
{
    public sealed class FishingSpot : Interactable
    {
        [SerializeField] private FishingSpotDefinition definition;
        [SerializeField] private FishingManager manager;

        public FishingSpotDefinition Definition => definition;

        public void Initialize(FishingSpotDefinition spotDefinition, FishingManager fishingManager)
        {
            definition = spotDefinition;
            manager = fishingManager;
        }

        private void Awake()
        {
            if (manager == null) manager = FindObjectOfType<FishingManager>();
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (!GameContext.IsReady) return false;
            if (definition == null) return false;
            if (manager == null) return false;
            if (manager.IsBusy) return false;

            var hour = GameContext.Clock.Hour;
            var weather = GameContext.Weather.Current;
            if (!FishingRules.IsTimeAllowed(definition.allowedTimeRange, hour)) return false;
            if (!FishingRules.IsWeatherAllowed(definition.allowedWeathers, weather)) return false;

            return true;
        }

        public override void Interact(GameObject interactor)
        {
            if (manager == null) return;
            manager.TryStartFishing(this);
        }
    }
}

