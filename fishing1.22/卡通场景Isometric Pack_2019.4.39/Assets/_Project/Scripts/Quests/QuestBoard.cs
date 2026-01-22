using System.Collections.Generic;
using CyberFishing.Core;
using CyberFishing.Interaction;
using UnityEngine;

namespace CyberFishing.Quests
{
    public sealed class QuestBoard : Interactable
    {
        [SerializeField] private List<QuestDefinition> availableQuests = new List<QuestDefinition>();
        public IReadOnlyList<QuestDefinition> AvailableQuests => availableQuests;

        public bool IsOpen { get; private set; }

        public void SetAvailableQuests(List<QuestDefinition> quests)
        {
            availableQuests = quests != null ? quests : new List<QuestDefinition>();
            if (GameContext.QuestSystem != null) GameContext.QuestSystem.RegisterDefinitions(availableQuests);
        }

        private void Start()
        {
            if (GameContext.QuestSystem == null) return;
            GameContext.QuestSystem.RegisterDefinitions(availableQuests);
        }

        public override void Interact(GameObject interactor)
        {
            IsOpen = !IsOpen;
        }

        public void Close()
        {
            IsOpen = false;
        }
    }
}

