using CyberFishing.Fishing;
using CyberFishing.InventorySystem;
using CyberFishing.Quests;
using UnityEngine;

namespace CyberFishing.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;
        [SerializeField] private QuestSystem questSystem;
        [SerializeField] private FishEncyclopedia encyclopedia;
        [SerializeField] private WeatherSystem weather;
        [SerializeField] private GameClock clock;
        [SerializeField] private SaveSystem saveSystem;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            inventory = inventory != null ? inventory : GetComponentInChildren<Inventory>(true);
            questSystem = questSystem != null ? questSystem : GetComponentInChildren<QuestSystem>(true);
            encyclopedia = encyclopedia != null ? encyclopedia : GetComponentInChildren<FishEncyclopedia>(true);
            weather = weather != null ? weather : GetComponentInChildren<WeatherSystem>(true);
            clock = clock != null ? clock : GetComponentInChildren<GameClock>(true);
            saveSystem = saveSystem != null ? saveSystem : GetComponentInChildren<SaveSystem>(true);

            if (inventory == null) inventory = gameObject.AddComponent<Inventory>();
            if (questSystem == null) questSystem = gameObject.AddComponent<QuestSystem>();
            if (encyclopedia == null) encyclopedia = gameObject.AddComponent<FishEncyclopedia>();
            if (weather == null) weather = gameObject.AddComponent<WeatherSystem>();
            if (clock == null) clock = gameObject.AddComponent<GameClock>();
            if (saveSystem == null) saveSystem = gameObject.AddComponent<SaveSystem>();

            GameContext.Inventory = inventory;
            GameContext.QuestSystem = questSystem;
            GameContext.Encyclopedia = encyclopedia;
            GameContext.Weather = weather;
            GameContext.Clock = clock;

            saveSystem.Initialize(inventory, encyclopedia, questSystem, weather, clock);
            var loaded = saveSystem.TryLoad();
            if (!loaded)
            {
                inventory.AddCoins(60);
                inventory.AddItem("bait_worm", 12);
                inventory.AddItem("bait_bread", 6);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus) return;
            if (saveSystem == null) return;
            saveSystem.Save();
        }

        private void OnApplicationQuit()
        {
            if (saveSystem == null) return;
            saveSystem.Save();
        }
    }
}

