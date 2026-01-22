using CyberFishing.InventorySystem;
using CyberFishing.Fishing;
using CyberFishing.Quests;
using UnityEngine;

namespace CyberFishing.Core
{
    public static class GameContext
    {
        public static Inventory Inventory { get; internal set; }
        public static QuestSystem QuestSystem { get; internal set; }
        public static FishEncyclopedia Encyclopedia { get; internal set; }
        public static WeatherSystem Weather { get; internal set; }
        public static GameClock Clock { get; internal set; }

        public static bool IsReady =>
            Inventory != null &&
            QuestSystem != null &&
            Encyclopedia != null &&
            Weather != null &&
            Clock != null;
    }
}

