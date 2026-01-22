using System.Collections.Generic;
using System.IO;
using CyberFishing.Core;
using CyberFishing.Fishing;
using CyberFishing.Interaction;
using CyberFishing.Player;
using CyberFishing.Quests;
using CyberFishing.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberFishing.EditorTools
{
    public static class FishingLevelBuilder
    {
        private const string ScenePath = "Assets/Scenes/Fishing/FishingLevel.unity";

        [MenuItem("Tools/CyberFishing/Create Or Update Fishing Level")]
        public static void CreateOrUpdate()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Scenes/Fishing");
            EnsureFolder("Assets/_Project");
            EnsureFolder("Assets/_Project/Data");
            EnsureFolder("Assets/_Project/Data/Fishing");
            EnsureFolder("Assets/_Project/Data/Quests");

            var data = CreateOrUpdateDataAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);

            CreateLighting();
            var bootstrap = CreateBootstrap(data);
            var player = CreatePlayer();
            CreateCamera(player.transform);
            CreateEnvironment();
            CreateFishingSpot(data, bootstrap);
            CreateQuestBoard(data);
            CreateVendor(data);
            CreatePickups();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("CyberFishing", $"已生成场景：{ScenePath}", "OK");
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            var parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            var name = Path.GetFileName(assetPath);
            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(name)) return;
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void CreateLighting()
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.65f, 1f);
        }

        private static GameObject CreateBootstrap(ProjectData data)
        {
            var root = new GameObject("Game");
            root.AddComponent<CyberFishing.InventorySystem.Inventory>();
            root.AddComponent<CyberFishing.Quests.QuestSystem>();
            root.AddComponent<CyberFishing.Fishing.FishEncyclopedia>();
            root.AddComponent<WeatherSystem>();
            root.AddComponent<GameClock>();
            var fishing = root.AddComponent<FishingManager>();
            var save = root.AddComponent<SaveSystem>();
            root.AddComponent<GameBootstrap>();
            root.AddComponent<OnGuiHud>();

            var fishingSo = new SerializedObject(fishing);
            var loadoutProp = fishingSo.FindProperty("loadout");
            if (loadoutProp != null)
            {
                loadoutProp.FindPropertyRelative("rod").objectReferenceValue = data.basicRod;
                loadoutProp.FindPropertyRelative("bait").objectReferenceValue = data.wormBait;
                fishingSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return root;
        }

        private static GameObject CreatePlayer()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Player";

            go.transform.position = new Vector3(-4f, 0f, -2f);
            go.AddComponent<TopDownPlayerController>();
            go.AddComponent<PlayerInteractor>();

            return go;
        }

        private static void CreateCamera(Transform player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;

            var follow = camGo.AddComponent<FollowCamera>();
            follow.SetTarget(player);
        }

        private static void CreateEnvironment()
        {
            var env = new GameObject("Environment");

            var ground = LoadPrefab("Tile_1 t:Prefab") ?? LoadPrefab("_Grid t:Prefab");
            if (ground != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(ground);
                instance.name = "Ground";
                instance.transform.SetParent(env.transform);
                instance.transform.position = Vector3.zero;
            }
            else
            {
                var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                plane.name = "Ground";
                plane.transform.SetParent(env.transform);
                plane.transform.localScale = new Vector3(4f, 1f, 4f);
            }

            var water = LoadPrefab("Water1 t:Prefab");
            if (water != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(water);
                instance.name = "Lake";
                instance.transform.SetParent(env.transform);
                instance.transform.position = new Vector3(6f, 0f, 4f);
            }
            else
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Lake";
                cube.transform.SetParent(env.transform);
                cube.transform.position = new Vector3(6f, 0f, 4f);
                cube.transform.localScale = new Vector3(10f, 0.1f, 8f);
            }

            var props = new[]
            {
                "Tree1_1 t:Prefab",
                "Bench1 t:Prefab",
                "Lamp_01 t:Prefab",
                "Bridge1 t:Prefab"
            };

            var positions = new[]
            {
                new Vector3(-1f, 0f, 3f),
                new Vector3(-2f, 0f, -1f),
                new Vector3(1f, 0f, -3f),
                new Vector3(3f, 0f, 4f)
            };

            for (var i = 0; i < props.Length; i++)
            {
                var prefab = LoadPrefab(props[i]);
                if (prefab == null) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.SetParent(env.transform);
                instance.transform.position = positions[i];
            }
        }

        private static void CreateFishingSpot(ProjectData data, GameObject bootstrap)
        {
            var spotGo = new GameObject("FishingSpot");
            spotGo.transform.position = new Vector3(2.5f, 0f, 2.5f);

            var spot = spotGo.AddComponent<FishingSpot>();
            spot.SetInteractionName("开始钓鱼");

            var so = new SerializedObject(spot);
            so.FindProperty("definition").objectReferenceValue = data.lakeSpot;
            so.FindProperty("manager").objectReferenceValue = bootstrap.GetComponent<FishingManager>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateQuestBoard(ProjectData data)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "QuestBoard";
            board.transform.position = new Vector3(-3f, 0.5f, 1.5f);
            board.transform.localScale = new Vector3(1.2f, 1f, 0.3f);

            var qb = board.AddComponent<QuestBoard>();
            qb.SetInteractionName("查看委托板");

            var so = new SerializedObject(qb);
            var list = so.FindProperty("availableQuests");
            list.ClearArray();
            for (var i = 0; i < data.quests.Count; i++)
            {
                list.InsertArrayElementAtIndex(i);
                list.GetArrayElementAtIndex(i).objectReferenceValue = data.quests[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateVendor(ProjectData data)
        {
            var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npc.name = "Vendor";
            npc.transform.position = new Vector3(-1.5f, 0.9f, 0f);
            npc.transform.localScale = new Vector3(1f, 1.2f, 1f);

            var vendor = npc.AddComponent<NpcVendor>();
            vendor.SetInteractionName("与商人交易");

            var so = new SerializedObject(vendor);
            var rods = so.FindProperty("rods");
            rods.ClearArray();
            for (var i = 0; i < data.rods.Count; i++)
            {
                rods.InsertArrayElementAtIndex(i);
                rods.GetArrayElementAtIndex(i).objectReferenceValue = data.rods[i];
            }

            var baits = so.FindProperty("baits");
            baits.ClearArray();
            for (var i = 0; i < data.baits.Count; i++)
            {
                baits.InsertArrayElementAtIndex(i);
                baits.GetArrayElementAtIndex(i).objectReferenceValue = data.baits[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePickups()
        {
            var baitPickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            baitPickup.name = "Pickup_BaitWorm";
            baitPickup.transform.position = new Vector3(-3.8f, 0.35f, -1f);
            baitPickup.transform.localScale = Vector3.one * 0.6f;
            var pickup = baitPickup.AddComponent<SimplePickup>();
            pickup.SetInteractionName("拾取鱼饵");

            var so = new SerializedObject(pickup);
            so.FindProperty("type").enumValueIndex = 0;
            so.FindProperty("itemId").stringValue = "bait_worm";
            so.FindProperty("amount").intValue = 5;
            so.ApplyModifiedPropertiesWithoutUndo();

            var coinPickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coinPickup.name = "Pickup_Coins";
            coinPickup.transform.position = new Vector3(-2.5f, 0.35f, -2.5f);
            coinPickup.transform.localScale = Vector3.one * 0.6f;
            var pickup2 = coinPickup.AddComponent<SimplePickup>();
            pickup2.SetInteractionName("拾取金币");
            var so2 = new SerializedObject(pickup2);
            so2.FindProperty("type").enumValueIndex = 1;
            so2.FindProperty("amount").intValue = 20;
            so2.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject LoadPrefab(string query)
        {
            var ids = AssetDatabase.FindAssets(query);
            if (ids == null || ids.Length == 0) return null;
            var path = AssetDatabase.GUIDToAssetPath(ids[0]);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static ProjectData CreateOrUpdateDataAssets()
        {
            var fishCarp = CreateOrLoad<FishDefinition>("Assets/_Project/Data/Fishing/Fish_Carp.asset");
            fishCarp.displayName = "鲤鱼";
            fishCarp.baseValue = 18;
            fishCarp.minWeightKg = 0.4f;
            fishCarp.maxWeightKg = 2.4f;
            fishCarp.minLengthCm = 25f;
            fishCarp.maxLengthCm = 70f;
            fishCarp.difficulty = 0.9f;
            fishCarp.rarityWeight = 55;
            fishCarp.preferredBait = BaitTag.Bread;
            fishCarp.preferredWeathers = new[] { WeatherType.Clear, WeatherType.Foggy };
            fishCarp.preferredTimeRange = new Vector2(6f, 18f);
            fishCarp.EnsureId();

            var fishCatfish = CreateOrLoad<FishDefinition>("Assets/_Project/Data/Fishing/Fish_Catfish.asset");
            fishCatfish.displayName = "鲶鱼";
            fishCatfish.baseValue = 32;
            fishCatfish.minWeightKg = 0.8f;
            fishCatfish.maxWeightKg = 5.8f;
            fishCatfish.minLengthCm = 45f;
            fishCatfish.maxLengthCm = 120f;
            fishCatfish.difficulty = 1.5f;
            fishCatfish.rarityWeight = 28;
            fishCatfish.preferredBait = BaitTag.Minnow;
            fishCatfish.preferredWeathers = new[] { WeatherType.Rain, WeatherType.Windy };
            fishCatfish.preferredTimeRange = new Vector2(16f, 6f);
            fishCatfish.EnsureId();

            var fishKoi = CreateOrLoad<FishDefinition>("Assets/_Project/Data/Fishing/Fish_GoldenKoi.asset");
            fishKoi.displayName = "金色锦鲤";
            fishKoi.baseValue = 120;
            fishKoi.minWeightKg = 1.1f;
            fishKoi.maxWeightKg = 3.2f;
            fishKoi.minLengthCm = 40f;
            fishKoi.maxLengthCm = 85f;
            fishKoi.difficulty = 2.2f;
            fishKoi.rarityWeight = 6;
            fishKoi.preferredBait = BaitTag.Shiny;
            fishKoi.preferredWeathers = new[] { WeatherType.Foggy, WeatherType.Clear };
            fishKoi.preferredTimeRange = new Vector2(4f, 10f);
            fishKoi.EnsureId();

            var fishBoot = CreateOrLoad<FishDefinition>("Assets/_Project/Data/Fishing/Fish_OldBoot.asset");
            fishBoot.displayName = "破靴子";
            fishBoot.baseValue = 1;
            fishBoot.minWeightKg = 0.2f;
            fishBoot.maxWeightKg = 0.6f;
            fishBoot.minLengthCm = 20f;
            fishBoot.maxLengthCm = 35f;
            fishBoot.difficulty = 0.6f;
            fishBoot.rarityWeight = 11;
            fishBoot.preferredBait = BaitTag.None;
            fishBoot.preferredWeathers = new[] { WeatherType.Rain, WeatherType.Clear, WeatherType.Windy, WeatherType.Foggy };
            fishBoot.preferredTimeRange = new Vector2(0f, 24f);
            fishBoot.EnsureId();

            var rodBasic = CreateOrLoad<RodDefinition>("Assets/_Project/Data/Fishing/Rod_Basic.asset");
            rodBasic.displayName = "木质鱼竿";
            rodBasic.reelPower = 1.0f;
            rodBasic.control = 1.0f;
            rodBasic.lineStrength = 35f;
            rodBasic.price = 60;
            rodBasic.EnsureId();

            var rodPro = CreateOrLoad<RodDefinition>("Assets/_Project/Data/Fishing/Rod_Pro.asset");
            rodPro.displayName = "复合鱼竿";
            rodPro.reelPower = 1.5f;
            rodPro.control = 1.35f;
            rodPro.lineStrength = 55f;
            rodPro.price = 180;
            rodPro.EnsureId();

            var rodHeavy = CreateOrLoad<RodDefinition>("Assets/_Project/Data/Fishing/Rod_Heavy.asset");
            rodHeavy.displayName = "重型鱼竿";
            rodHeavy.reelPower = 1.15f;
            rodHeavy.control = 1.0f;
            rodHeavy.lineStrength = 75f;
            rodHeavy.price = 260;
            rodHeavy.EnsureId();

            var baitWorm = CreateOrLoad<BaitDefinition>("Assets/_Project/Data/Fishing/Bait_Worm.asset");
            baitWorm.displayName = "蚯蚓";
            baitWorm.tag = BaitTag.Worm;
            baitWorm.biteRateMultiplier = 1.0f;
            baitWorm.price = 4;
            baitWorm.inventoryItemId = "bait_worm";
            baitWorm.EnsureId();

            var baitBread = CreateOrLoad<BaitDefinition>("Assets/_Project/Data/Fishing/Bait_Bread.asset");
            baitBread.displayName = "面包团";
            baitBread.tag = BaitTag.Bread;
            baitBread.biteRateMultiplier = 1.15f;
            baitBread.price = 6;
            baitBread.inventoryItemId = "bait_bread";
            baitBread.EnsureId();

            var baitMinnow = CreateOrLoad<BaitDefinition>("Assets/_Project/Data/Fishing/Bait_Minnow.asset");
            baitMinnow.displayName = "小鱼饵";
            baitMinnow.tag = BaitTag.Minnow;
            baitMinnow.biteRateMultiplier = 0.95f;
            baitMinnow.price = 10;
            baitMinnow.inventoryItemId = "bait_minnow";
            baitMinnow.EnsureId();

            var baitShiny = CreateOrLoad<BaitDefinition>("Assets/_Project/Data/Fishing/Bait_Shiny.asset");
            baitShiny.displayName = "闪亮饵";
            baitShiny.tag = BaitTag.Shiny;
            baitShiny.biteRateMultiplier = 0.75f;
            baitShiny.price = 25;
            baitShiny.inventoryItemId = "bait_shiny";
            baitShiny.EnsureId();

            var spot = CreateOrLoad<FishingSpotDefinition>("Assets/_Project/Data/Fishing/Spot_Lake.asset");
            spot.displayName = "湖泊钓点";
            spot.allowedWeathers = new[] { WeatherType.Clear, WeatherType.Rain, WeatherType.Windy, WeatherType.Foggy };
            spot.allowedTimeRange = new Vector2(0f, 24f);
            spot.fish = new List<FishEntry>
            {
                new FishEntry { fish = fishCarp, weight = 55 },
                new FishEntry { fish = fishCatfish, weight = 26 },
                new FishEntry { fish = fishKoi, weight = 6 },
                new FishEntry { fish = fishBoot, weight = 13 }
            };
            spot.EnsureId();

            var q1 = CreateOrLoad<QuestDefinition>("Assets/_Project/Data/Quests/Quest_CarpStart.asset");
            q1.title = "新手委托：鲤鱼一条";
            q1.description = "先从容易的开始。捕获 1 条鲤鱼。";
            q1.rewardCoins = 25;
            q1.objectives = new List<QuestObjective>
            {
                new QuestObjective { type = QuestObjectiveType.CatchFish, fish = fishCarp, targetCount = 1 }
            };
            q1.EnsureId();

            var q2 = CreateOrLoad<QuestDefinition>("Assets/_Project/Data/Quests/Quest_Catfish.asset");
            q2.title = "委托：夜钓鲶鱼";
            q2.description = "黄昏到清晨更容易遇到。捕获 2 条鲶鱼。";
            q2.rewardCoins = 90;
            q2.objectives = new List<QuestObjective>
            {
                new QuestObjective { type = QuestObjectiveType.CatchFish, fish = fishCatfish, targetCount = 2 }
            };
            q2.EnsureId();

            var q3 = CreateOrLoad<QuestDefinition>("Assets/_Project/Data/Quests/Quest_GetRich.asset");
            q3.title = "委托：积累资金";
            q3.description = "通过出售鱼获攒够金币。拥有 200 金币。";
            q3.rewardCoins = 60;
            q3.objectives = new List<QuestObjective>
            {
                new QuestObjective { type = QuestObjectiveType.EarnCoins, targetCoins = 200 }
            };
            q3.EnsureId();

            SaveAll(new Object[]
            {
                fishCarp, fishCatfish, fishKoi, fishBoot,
                rodBasic, rodPro, rodHeavy,
                baitWorm, baitBread, baitMinnow, baitShiny,
                spot, q1, q2, q3
            });

            return new ProjectData
            {
                basicRod = rodBasic,
                wormBait = baitWorm,
                lakeSpot = spot,
                rods = new List<RodDefinition> { rodBasic, rodPro, rodHeavy },
                baits = new List<BaitDefinition> { baitWorm, baitBread, baitMinnow, baitShiny },
                quests = new List<QuestDefinition> { q1, q2, q3 }
            };
        }

        private static T CreateOrLoad<T>(string assetPath) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        private static void SaveAll(IEnumerable<Object> objects)
        {
            foreach (var o in objects)
            {
                if (o == null) continue;
                EditorUtility.SetDirty(o);
            }
            AssetDatabase.SaveAssets();
        }

        private sealed class ProjectData
        {
            public RodDefinition basicRod;
            public BaitDefinition wormBait;
            public FishingSpotDefinition lakeSpot;
            public List<RodDefinition> rods = new List<RodDefinition>();
            public List<BaitDefinition> baits = new List<BaitDefinition>();
            public List<QuestDefinition> quests = new List<QuestDefinition>();
        }
    }
}

