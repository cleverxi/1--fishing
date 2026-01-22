using System.Collections.Generic;
using System.Linq;
using CyberFishing.Core;
using CyberFishing.Fishing;
using CyberFishing.Interaction;
using CyberFishing.InventorySystem;
using CyberFishing.Player;
using CyberFishing.Quests;
using UnityEngine;

namespace CyberFishing.UI
{
    public sealed class OnGuiHud : MonoBehaviour
    {
        [SerializeField] private bool showHud = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.F1;
        [SerializeField] private KeyCode inventoryKey = KeyCode.P;
        [SerializeField] private KeyCode encyclopediaKey = KeyCode.O;
        [SerializeField] private KeyCode questsKey = KeyCode.Q;

        private bool inventoryOpen;
        private bool encyclopediaOpen;
        private bool questsOpen;

        private PlayerInteractor interactor;
        private FishingManager fishing;
        private QuestBoard questBoard;
        private NpcVendor vendor;
        private TopDownPlayerController player;
        private NpcVendor vendorComponent;

        private Vector2 inventoryScroll;
        private Vector2 encyclopediaScroll;
        private Vector2 questScroll;

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey)) showHud = !showHud;
            if (!showHud) return;

            if (Input.GetKeyDown(inventoryKey)) inventoryOpen = !inventoryOpen;
            if (Input.GetKeyDown(encyclopediaKey)) encyclopediaOpen = !encyclopediaOpen;
            if (Input.GetKeyDown(questsKey)) questsOpen = !questsOpen;

            if (interactor == null) interactor = FindObjectOfType<PlayerInteractor>();
            if (fishing == null) fishing = FindObjectOfType<FishingManager>();
            if (questBoard == null) questBoard = FindObjectOfType<QuestBoard>();
            if (vendor == null) vendor = FindObjectOfType<NpcVendor>();
            if (player == null && CyberFishing.Core.RuntimeAutoBootstrap.TryGetSpawnedPlayer(out var p)) player = p;
            if (vendorComponent == null) vendorComponent = FindObjectOfType<NpcVendor>();
        }

        private void OnGUI()
        {
            if (!showHud) return;
            if (!GameContext.IsReady) return;

            DrawTopBar();
            DrawInteractionHint();

            if (inventoryOpen) DrawInventoryWindow();
            if (encyclopediaOpen) DrawEncyclopediaWindow();
            if (questsOpen) DrawQuestsWindow();

            if (questBoard != null && questBoard.IsOpen) DrawQuestBoardWindow();
            if (vendor != null && vendor.IsOpen) DrawVendorWindow();

            if (fishing != null && fishing.TryGetStatus(out var status)) DrawFishingStatus(status);
        }

        private void DrawTopBar()
        {
            var hour = GameContext.Clock.Hour;
            var weather = GameContext.Weather.Current;
            var coins = GameContext.Inventory.Coins;

            GUILayout.BeginArea(new Rect(10, 10, 520, 40));
            GUILayout.BeginHorizontal("box");
            GUILayout.Label($"时间：{hour:00.0}h  天气：{weather}  金币：{coins}");
            GUILayout.FlexibleSpace();
            var playerPos = player != null ? $"玩家({player.transform.position.x:0.0},{player.transform.position.y:0.0},{player.transform.position.z:0.0})" : "玩家(未找到)";
            var vendorPos = vendorComponent != null ? $"商人({vendorComponent.transform.position.x:0.0},{vendorComponent.transform.position.y:0.0},{vendorComponent.transform.position.z:0.0})" : "商人(未找到)";
            GUILayout.Label($"Tab切换视角模式  |  右键旋转  滚轮缩放  |  E交互/开始钓鱼  Space收线  |  F2聚焦玩家  |  {playerPos}  |  {vendorPos}");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawInteractionHint()
        {
            if (interactor == null) return;
            var current = interactor.Current;
            if (current == null) return;

            var label = current.InteractionName;
            GUILayout.BeginArea(new Rect(10, 56, 520, 36));
            GUILayout.BeginHorizontal("box");
            GUILayout.Label($"E：{label}");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawInventoryWindow()
        {
            var width = Mathf.Min(360, Screen.width - 20);
            var height = Mathf.Min(420, Screen.height - 150);
            var rect = new Rect(10, 100, width, height);
            GUI.Window(101, rect, _ =>
            {
                inventoryScroll = GUILayout.BeginScrollView(inventoryScroll);
                GUILayout.Label($"金币：{GameContext.Inventory.Coins}");

                GUILayout.Space(8);
                GUILayout.Label("道具");
                foreach (var kv in GameContext.Inventory.Stacks.OrderBy(k => k.Key))
                {
                    GUILayout.BeginHorizontal("box");
                    GUILayout.Label(kv.Key);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label($"x{kv.Value}");
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(8);
                GUILayout.Label("鱼获（可在商人处一键卖出）");
                foreach (var r in GameContext.Inventory.FishRecords.OrderByDescending(x => x.totalValue))
                {
                    GUILayout.BeginHorizontal("box");
                    GUILayout.Label(r.fishId);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label($"x{r.count}  总价{r.totalValue}");
                    GUILayout.EndHorizontal();
                }

                GUILayout.EndScrollView();
            }, "背包");
        }

        private void DrawEncyclopediaWindow()
        {
            var width = Mathf.Min(360, Screen.width - 20);
            var height = Mathf.Min(420, Screen.height - 150);
            var x = Mathf.Clamp(380, 10, Mathf.Max(10, Screen.width - width - 10));
            var rect = new Rect(x, 100, width, height);
            GUI.Window(102, rect, _ =>
            {
                encyclopediaScroll = GUILayout.BeginScrollView(encyclopediaScroll);
                GUILayout.Label("鱼类图鉴");
                foreach (var e in GameContext.Encyclopedia.Entries.OrderByDescending(x => x.caughtCount))
                {
                    GUILayout.BeginHorizontal("box");
                    GUILayout.Label(e.fishId);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label($"次数{e.caughtCount}  最佳{e.bestWeightKg:0.00}kg/{e.bestLengthCm:0}cm");
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
            }, "图鉴");
        }

        private void DrawQuestsWindow()
        {
            var width = Mathf.Min(360, Screen.width - 20);
            var height = Mathf.Min(420, Screen.height - 150);
            var x = Mathf.Max(10, Screen.width - width - 10);
            var rect = new Rect(x, 100, width, height);
            GUI.Window(103, rect, _ =>
            {
                questScroll = GUILayout.BeginScrollView(questScroll);
                GUILayout.Label("进行中的任务");
                foreach (var p in GameContext.QuestSystem.Active)
                {
                    var def = ResolveQuestDefinition(p.questId);
                    GUILayout.BeginVertical("box");
                    GUILayout.Label(def != null ? def.title : p.questId);
                    GUILayout.Label(p.completed ? "状态：已完成（奖励已发放）" : "状态：进行中");

                    if (def != null && def.objectives != null)
                    {
                        for (var i = 0; i < def.objectives.Count; i++)
                        {
                            var obj = def.objectives[i];
                            if (obj == null) continue;
                            var progress = p.objectiveProgress != null && i < p.objectiveProgress.Length ? p.objectiveProgress[i] : 0;
                            if (obj.type == QuestObjectiveType.CatchFish)
                            {
                                var name = obj.fish != null ? obj.fish.displayName : obj.fishId;
                                GUILayout.Label($"捕获：{name}  {progress}/{Mathf.Max(1, obj.targetCount)}");
                            }
                            else if (obj.type == QuestObjectiveType.EarnCoins)
                            {
                                GUILayout.Label($"金币：{progress}/{Mathf.Max(1, obj.targetCoins)}");
                            }
                        }
                    }
                    GUILayout.EndVertical();
                }
                GUILayout.EndScrollView();
            }, "任务");
        }

        private QuestDefinition ResolveQuestDefinition(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId)) return null;
            foreach (var d in GameContext.QuestSystem.Definitions)
            {
                if (d == null) continue;
                d.EnsureId();
                if (d.Id == questId) return d;
            }
            return null;
        }

        private void DrawQuestBoardWindow()
        {
            var width = Mathf.Min(520, Screen.width - 20);
            var height = Mathf.Min(260, Screen.height - 120);
            var rect = new Rect(10, 100, width, height);
            GUI.Window(104, rect, _ =>
            {
                GUILayout.Label("委托板");
                GUILayout.Space(4);
                if (questBoard == null) return;

                foreach (var q in questBoard.AvailableQuests)
                {
                    if (q == null) continue;
                    q.EnsureId();
                    GUILayout.BeginVertical("box");
                    GUILayout.Label(q.title);
                    if (!string.IsNullOrWhiteSpace(q.description)) GUILayout.Label(q.description);
                    GUILayout.Label($"奖励：{Mathf.Max(0, q.rewardCoins)}金币");

                    var active = GameContext.QuestSystem.IsActive(q.Id);
                    GUI.enabled = !active;
                    if (GUILayout.Button(active ? "已接受" : "接受任务"))
                    {
                        GameContext.QuestSystem.TryAccept(q);
                    }
                    GUI.enabled = true;
                    GUILayout.EndVertical();
                }

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("关闭")) questBoard.Close();
            }, "任务委托");
        }

        private void DrawVendorWindow()
        {
            var width = Mathf.Min(570, Screen.width - 20);
            var height = Mathf.Min(260, Screen.height - 120);
            var x = Mathf.Max(10, Screen.width - width - 10);
            var rect = new Rect(x, 100, width, height);
            GUI.Window(105, rect, _ =>
            {
                if (vendor == null) return;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("一键卖出所有鱼获", GUILayout.Width(160)))
                {
                    var earned = vendor.SellAllFish();
                    if (earned > 0) GameContext.QuestSystem.NotifyCoinsEarned(earned);
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("关闭", GUILayout.Width(80))) vendor.Close();
                GUILayout.EndHorizontal();

                GUILayout.Space(6);
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical("box", GUILayout.Width(270));
                GUILayout.Label("鱼饵");
                foreach (var b in vendor.Baits)
                {
                    if (b == null) continue;
                    var price = Mathf.Max(0, b.price);
                    if (GUILayout.Button($"{b.displayName}  {price}金币"))
                    {
                        vendor.TryBuyBait(b, 1);
                    }
                }
                GUILayout.EndVertical();

                GUILayout.BeginVertical("box", GUILayout.Width(270));
                GUILayout.Label("鱼竿");
                foreach (var r in vendor.Rods)
                {
                    if (r == null) continue;
                    if (GUILayout.Button($"{r.displayName}  {Mathf.Max(0, r.price)}金币"))
                    {
                        vendor.TryBuyRod(r);
                    }
                }
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }, "商人");
        }

        private void DrawFishingStatus(FishingStatus status)
        {
            var rect = new Rect(10, Screen.height - 120, 520, 110);
            GUILayout.BeginArea(rect, "box");
            GUILayout.Label($"钓鱼状态：{status.state}  钓点：{status.spotName}");
            GUILayout.BeginHorizontal();
            if (fishing != null && GUILayout.Button("退出钓鱼（Esc）", GUILayout.Width(140)))
            {
                fishing.RequestExit();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (!string.IsNullOrWhiteSpace(status.resultMessage))
            {
                GUILayout.Label(status.resultMessage);
                GUILayout.Label("按 Enter / 鼠标左键 / Esc 退出");
            }
            else
            {
                if (status.state == "WaitingBite") GUILayout.Label("等待咬钩…");
                if (status.state == "Hooked") GUILayout.Label("按住空格或鼠标左键收线，注意张力别过高");

                GUILayout.BeginHorizontal();
                GUILayout.Label($"张力 {status.tension:0.00}", GUILayout.Width(110));
                GUILayout.HorizontalSlider(status.tension, 0f, 1f);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUILayout.Label($"鱼力 {status.stamina:0.00}", GUILayout.Width(110));
                GUILayout.HorizontalSlider(status.stamina, 0f, 2.6f);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }
    }
}

