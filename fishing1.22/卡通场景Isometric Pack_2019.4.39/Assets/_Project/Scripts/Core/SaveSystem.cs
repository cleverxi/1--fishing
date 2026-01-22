using System;
using System.Text;
using CyberFishing.Fishing;
using CyberFishing.InventorySystem;
using CyberFishing.Quests;
using UnityEngine;

namespace CyberFishing.Core
{
    public sealed class SaveSystem : MonoBehaviour
    {
        [Serializable]
        private sealed class SaveData
        {
            public InventorySaveData inventory;
            public EncyclopediaSaveData encyclopedia;
            public QuestSaveData quests;
            public WeatherSaveData weather;
            public ClockSaveData clock;
        }

        [Serializable]
        private sealed class WeatherSaveData
        {
            public WeatherType current;
            public bool autoChange;
        }

        [Serializable]
        private sealed class ClockSaveData
        {
            public float hour;
            public int dayIndex;
            public bool run;
        }

        [SerializeField] private string fileName = "save_fishing.json";

        private Inventory inventory;
        private FishEncyclopedia encyclopedia;
        private QuestSystem questSystem;
        private WeatherSystem weather;
        private GameClock clock;

        private string KeyPrefix => string.IsNullOrWhiteSpace(fileName) ? "save_fishing" : fileName;
        private string Key(string suffix) => $"{KeyPrefix}:{suffix}";

        public void Initialize(
            Inventory inventory,
            FishEncyclopedia encyclopedia,
            QuestSystem questSystem,
            WeatherSystem weather,
            GameClock clock)
        {
            this.inventory = inventory;
            this.encyclopedia = encyclopedia;
            this.questSystem = questSystem;
            this.weather = weather;
            this.clock = clock;
        }

        public void Save()
        {
            if (inventory == null || encyclopedia == null || questSystem == null || weather == null || clock == null) return;

            var data = new SaveData
            {
                inventory = inventory.CreateSaveData(),
                encyclopedia = encyclopedia.CreateSaveData(),
                quests = questSystem.CreateSaveData(),
                weather = new WeatherSaveData { current = weather.Current, autoChange = weather.AutoChange },
                clock = new ClockSaveData { hour = clock.Hour, dayIndex = clock.DayIndex, run = clock.Run }
            };

            PlayerPrefs.SetInt(Key("v"), 1);
            WriteInventory(data.inventory);
            WriteEncyclopedia(data.encyclopedia);
            WriteQuests(data.quests);
            PlayerPrefs.SetInt(Key("weather.current"), (int)data.weather.current);
            PlayerPrefs.SetInt(Key("weather.auto"), data.weather.autoChange ? 1 : 0);
            PlayerPrefs.SetFloat(Key("clock.hour"), data.clock.hour);
            PlayerPrefs.SetInt(Key("clock.day"), data.clock.dayIndex);
            PlayerPrefs.SetInt(Key("clock.run"), data.clock.run ? 1 : 0);
            PlayerPrefs.Save();
        }

        public bool TryLoad()
        {
            if (inventory == null || encyclopedia == null || questSystem == null || weather == null || clock == null) return false;
            if (!PlayerPrefs.HasKey(Key("v"))) return false;

            var data = new SaveData
            {
                inventory = ReadInventory(),
                encyclopedia = ReadEncyclopedia(),
                quests = ReadQuests(),
                weather = new WeatherSaveData
                {
                    current = (WeatherType)PlayerPrefs.GetInt(Key("weather.current"), 0),
                    autoChange = PlayerPrefs.GetInt(Key("weather.auto"), 1) != 0
                },
                clock = new ClockSaveData
                {
                    hour = PlayerPrefs.GetFloat(Key("clock.hour"), 8f),
                    dayIndex = PlayerPrefs.GetInt(Key("clock.day"), 0),
                    run = PlayerPrefs.GetInt(Key("clock.run"), 1) != 0
                }
            };

            if (data.inventory != null) inventory.ApplySaveData(data.inventory);
            if (data.encyclopedia != null) encyclopedia.ApplySaveData(data.encyclopedia);
            if (data.quests != null) questSystem.ApplySaveData(data.quests);
            if (data.weather != null)
            {
                weather.SetWeather(data.weather.current);
                weather.AutoChange = data.weather.autoChange;
            }
            if (data.clock != null)
            {
                clock.SetTime(data.clock.hour, data.clock.dayIndex);
                clock.Run = data.clock.run;
            }

            return true;
        }

        private void WriteInventory(InventorySaveData inv)
        {
            PlayerPrefs.SetInt(Key("inv.coins"), inv != null ? inv.coins : 0);

            var sbStacks = new StringBuilder();
            if (inv?.stacks != null)
            {
                for (var i = 0; i < inv.stacks.Length; i++)
                {
                    var s = inv.stacks[i];
                    if (s == null || string.IsNullOrWhiteSpace(s.itemId) || s.count <= 0) continue;
                    sbStacks.Append(Encode(s.itemId)).Append(':').Append(s.count).Append(';');
                }
            }
            PlayerPrefs.SetString(Key("inv.stacks"), sbStacks.ToString());

            var sbFish = new StringBuilder();
            if (inv?.fishRecords != null)
            {
                for (var i = 0; i < inv.fishRecords.Length; i++)
                {
                    var r = inv.fishRecords[i];
                    if (r == null || string.IsNullOrWhiteSpace(r.fishId) || r.count <= 0) continue;
                    sbFish
                        .Append(Encode(r.fishId)).Append(':')
                        .Append(r.count).Append(':')
                        .Append(r.bestWeightKg.ToString("R")).Append(':')
                        .Append(r.bestLengthCm.ToString("R")).Append(':')
                        .Append(r.totalValue).Append(';');
                }
            }
            PlayerPrefs.SetString(Key("inv.fish"), sbFish.ToString());
        }

        private InventorySaveData ReadInventory()
        {
            var inv = new InventorySaveData
            {
                coins = PlayerPrefs.GetInt(Key("inv.coins"), 0)
            };

            var stacksRaw = PlayerPrefs.GetString(Key("inv.stacks"), "");
            inv.stacks = ParseStacks(stacksRaw);

            var fishRaw = PlayerPrefs.GetString(Key("inv.fish"), "");
            inv.fishRecords = ParseFishRecords(fishRaw);

            return inv;
        }

        private static ItemStack[] ParseStacks(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<ItemStack>();
            var parts = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new System.Collections.Generic.List<ItemStack>(parts.Length);

            for (var i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var fields = p.Split(':');
                if (fields.Length != 2) continue;
                var id = Decode(fields[0]);
                if (string.IsNullOrWhiteSpace(id)) continue;
                if (!int.TryParse(fields[1], out var count)) continue;
                if (count <= 0) continue;
                list.Add(new ItemStack(id, count));
            }

            return list.ToArray();
        }

        private static FishCatchRecord[] ParseFishRecords(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<FishCatchRecord>();
            var parts = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new System.Collections.Generic.List<FishCatchRecord>(parts.Length);

            for (var i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                var fields = p.Split(':');
                if (fields.Length != 5) continue;
                var id = Decode(fields[0]);
                if (string.IsNullOrWhiteSpace(id)) continue;
                if (!int.TryParse(fields[1], out var count)) continue;
                if (!float.TryParse(fields[2], out var bestW)) bestW = 0f;
                if (!float.TryParse(fields[3], out var bestL)) bestL = 0f;
                if (!int.TryParse(fields[4], out var total)) total = 0;
                if (count <= 0) continue;

                list.Add(new FishCatchRecord
                {
                    fishId = id,
                    count = count,
                    bestWeightKg = bestW,
                    bestLengthCm = bestL,
                    totalValue = total
                });
            }

            return list.ToArray();
        }

        private void WriteEncyclopedia(EncyclopediaSaveData data)
        {
            var sb = new StringBuilder();
            if (data?.entries != null)
            {
                for (var i = 0; i < data.entries.Length; i++)
                {
                    var e = data.entries[i];
                    if (e == null || string.IsNullOrWhiteSpace(e.fishId) || e.caughtCount <= 0) continue;
                    sb
                        .Append(Encode(e.fishId)).Append(':')
                        .Append(e.caughtCount).Append(':')
                        .Append(e.bestWeightKg.ToString("R")).Append(':')
                        .Append(e.bestLengthCm.ToString("R")).Append(';');
                }
            }
            PlayerPrefs.SetString(Key("ency"), sb.ToString());
        }

        private EncyclopediaSaveData ReadEncyclopedia()
        {
            var raw = PlayerPrefs.GetString(Key("ency"), "");
            if (string.IsNullOrWhiteSpace(raw)) return new EncyclopediaSaveData { entries = Array.Empty<EncyclopediaEntry>() };

            var parts = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new System.Collections.Generic.List<EncyclopediaEntry>(parts.Length);

            for (var i = 0; i < parts.Length; i++)
            {
                var fields = parts[i].Split(':');
                if (fields.Length != 4) continue;
                var fishId = Decode(fields[0]);
                if (string.IsNullOrWhiteSpace(fishId)) continue;
                if (!int.TryParse(fields[1], out var count)) continue;
                if (!float.TryParse(fields[2], out var bestW)) bestW = 0f;
                if (!float.TryParse(fields[3], out var bestL)) bestL = 0f;
                if (count <= 0) continue;

                list.Add(new EncyclopediaEntry
                {
                    fishId = fishId,
                    caughtCount = count,
                    bestWeightKg = bestW,
                    bestLengthCm = bestL
                });
            }

            return new EncyclopediaSaveData { entries = list.ToArray() };
        }

        private void WriteQuests(QuestSaveData data)
        {
            var sb = new StringBuilder();
            if (data?.active != null)
            {
                for (var i = 0; i < data.active.Length; i++)
                {
                    var q = data.active[i];
                    if (q == null || string.IsNullOrWhiteSpace(q.questId)) continue;
                    sb.Append(Encode(q.questId)).Append(':').Append(q.completed ? '1' : '0').Append(':');
                    if (q.objectiveProgress != null && q.objectiveProgress.Length > 0)
                    {
                        for (var k = 0; k < q.objectiveProgress.Length; k++)
                        {
                            if (k > 0) sb.Append(',');
                            sb.Append(q.objectiveProgress[k]);
                        }
                    }
                    sb.Append(';');
                }
            }
            PlayerPrefs.SetString(Key("quests"), sb.ToString());
        }

        private QuestSaveData ReadQuests()
        {
            var raw = PlayerPrefs.GetString(Key("quests"), "");
            if (string.IsNullOrWhiteSpace(raw)) return new QuestSaveData { active = Array.Empty<QuestProgress>() };

            var parts = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new System.Collections.Generic.List<QuestProgress>(parts.Length);

            for (var i = 0; i < parts.Length; i++)
            {
                var fields = parts[i].Split(':');
                if (fields.Length < 2) continue;
                var questId = Decode(fields[0]);
                if (string.IsNullOrWhiteSpace(questId)) continue;
                var completed = fields[1] == "1";
                var progress = Array.Empty<int>();

                if (fields.Length >= 3 && !string.IsNullOrWhiteSpace(fields[2]))
                {
                    var nums = fields[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    progress = new int[nums.Length];
                    for (var k = 0; k < nums.Length; k++)
                    {
                        if (!int.TryParse(nums[k], out progress[k])) progress[k] = 0;
                    }
                }

                list.Add(new QuestProgress
                {
                    questId = questId,
                    completed = completed,
                    objectiveProgress = progress
                });
            }

            return new QuestSaveData { active = list.ToArray() };
        }

        private static string Encode(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            return Convert.ToBase64String(bytes);
        }

        private static string Decode(string b64)
        {
            try
            {
                var bytes = Convert.FromBase64String(b64);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return null;
            }
        }
    }
}

