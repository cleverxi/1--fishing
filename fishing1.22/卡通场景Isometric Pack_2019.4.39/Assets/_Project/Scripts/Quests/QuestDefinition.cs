using System;
using System.Collections.Generic;
using CyberFishing.Fishing;
using UnityEngine;

namespace CyberFishing.Quests
{
    public enum QuestObjectiveType
    {
        CatchFish = 0,
        EarnCoins = 1
    }

    [Serializable]
    public sealed class QuestObjective
    {
        public QuestObjectiveType type;
        public FishDefinition fish;
        public string fishId;
        public int targetCount = 1;
        public int targetCoins = 50;
    }

    [CreateAssetMenu(menuName = "CyberFishing/Quests/Quest Definition")]
    public sealed class QuestDefinition : IdScriptableObject
    {
        public string title = "Quest";
        [TextArea(2, 8)] public string description;
        public int rewardCoins = 30;
        public List<QuestObjective> objectives = new List<QuestObjective>();
    }
}

