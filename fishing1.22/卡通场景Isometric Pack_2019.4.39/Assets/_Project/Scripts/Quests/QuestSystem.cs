using System;
using System.Collections.Generic;
using CyberFishing.Core;
using CyberFishing.InventorySystem;
using UnityEngine;

namespace CyberFishing.Quests
{
    [Serializable]
    public sealed class QuestProgress
    {
        public string questId;
        public bool completed;
        public int[] objectiveProgress;
    }

    [Serializable]
    public sealed class QuestSaveData
    {
        public QuestProgress[] active;
    }

    public sealed class QuestSystem : MonoBehaviour
    {
        private readonly Dictionary<string, QuestDefinition> definitions = new Dictionary<string, QuestDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, QuestProgress> active = new Dictionary<string, QuestProgress>(StringComparer.Ordinal);

        public IReadOnlyCollection<QuestProgress> Active => active.Values;
        public IReadOnlyCollection<QuestDefinition> Definitions => definitions.Values;

        public event Action OnChanged;

        public bool IsActive(string questId) => !string.IsNullOrWhiteSpace(questId) && active.ContainsKey(questId);

        public bool TryAccept(QuestDefinition quest)
        {
            if (quest == null) return false;
            quest.EnsureId();
            if (active.ContainsKey(quest.Id)) return false;

            definitions[quest.Id] = quest;
            var progress = new QuestProgress
            {
                questId = quest.Id,
                completed = false,
                objectiveProgress = quest.objectives != null ? new int[quest.objectives.Count] : Array.Empty<int>()
            };

            active.Add(quest.Id, progress);
            OnChanged?.Invoke();
            return true;
        }

        public void NotifyFishCaught(string fishId, int value)
        {
            if (string.IsNullOrWhiteSpace(fishId)) return;
            EvaluateAll();
        }

        public void NotifyCoinsEarned(int amount)
        {
            if (amount <= 0) return;
            EvaluateAll();
        }

        public void RegisterDefinitions(IEnumerable<QuestDefinition> quests)
        {
            if (quests == null) return;
            foreach (var q in quests)
            {
                if (q == null) continue;
                q.EnsureId();
                definitions[q.Id] = q;
            }
            EvaluateAll();
        }

        public void ApplyQuestProgress(QuestDefinition quest, QuestProgress progress)
        {
            if (quest == null || progress == null) return;
            quest.EnsureId();
            if (progress.objectiveProgress == null) progress.objectiveProgress = Array.Empty<int>();
            definitions[quest.Id] = quest;
            active[quest.Id] = progress;
            OnChanged?.Invoke();
        }

        public void EvaluateAndReward(QuestDefinition quest, Inventory inventory)
        {
            if (quest == null || inventory == null) return;
            quest.EnsureId();
            if (!active.TryGetValue(quest.Id, out var progress)) return;
            if (progress.completed) return;

            var allDone = true;
            for (var i = 0; i < quest.objectives.Count; i++)
            {
                var obj = quest.objectives[i];
                if (obj == null) continue;
                if (obj.type == QuestObjectiveType.CatchFish)
                {
                    var requiredFishId = ResolveFishId(obj);
                    if (string.IsNullOrWhiteSpace(requiredFishId)) continue;
                    var record = FindFishRecord(inventory, requiredFishId);
                    var current = record != null ? record.count : 0;
                    progress.objectiveProgress[i] = current;
                    if (current < Mathf.Max(1, obj.targetCount)) allDone = false;
                }
                else if (obj.type == QuestObjectiveType.EarnCoins)
                {
                    var current = inventory.Coins;
                    progress.objectiveProgress[i] = current;
                    if (current < Mathf.Max(1, obj.targetCoins)) allDone = false;
                }
            }

            if (!allDone) return;

            progress.completed = true;
            inventory.AddCoins(Mathf.Max(0, quest.rewardCoins));
            OnChanged?.Invoke();
        }

        private void EvaluateAll()
        {
            var inventory = GameContext.Inventory;
            if (inventory == null) return;

            foreach (var kv in active)
            {
                if (!definitions.TryGetValue(kv.Key, out var def) || def == null) continue;
                EvaluateAndReward(def, inventory);
            }

            OnChanged?.Invoke();
        }

        private static string ResolveFishId(QuestObjective obj)
        {
            if (obj.fish != null)
            {
                obj.fish.EnsureId();
                return obj.fish.Id;
            }
            return obj.fishId;
        }

        private static FishCatchRecord FindFishRecord(Inventory inventory, string fishId)
        {
            foreach (var r in inventory.FishRecords)
            {
                if (r == null) continue;
                if (r.fishId == fishId) return r;
            }
            return null;
        }

        public QuestSaveData CreateSaveData()
        {
            var list = new List<QuestProgress>(active.Values.Count);
            foreach (var p in active.Values)
            {
                list.Add(new QuestProgress
                {
                    questId = p.questId,
                    completed = p.completed,
                    objectiveProgress = p.objectiveProgress != null ? (int[])p.objectiveProgress.Clone() : Array.Empty<int>()
                });
            }
            return new QuestSaveData { active = list.ToArray() };
        }

        public void ApplySaveData(QuestSaveData data)
        {
            active.Clear();
            if (data?.active == null) return;
            foreach (var p in data.active)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.questId)) continue;
                if (p.objectiveProgress == null) p.objectiveProgress = Array.Empty<int>();
                active[p.questId] = p;
            }
            OnChanged?.Invoke();
        }
    }
}

