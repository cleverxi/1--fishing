using System;
using System.Collections.Generic;
using CyberFishing.Fishing;
using CyberFishing.Interaction;
using CyberFishing.InventorySystem;
using CyberFishing.Player;
using CyberFishing.Quests;
using CyberFishing.UI;
using UnityEngine;

namespace CyberFishing.Core
{
    public static class RuntimeAutoBootstrap
    {
        private static bool bootstrapped;
        private static bool showDebugMarkers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            bootstrapped = false;
            showDebugMarkers = false;
        }
        
        private static TopDownPlayerController playerRef;
        public static bool TryGetSpawnedPlayer(out TopDownPlayerController player)
        {
            player = playerRef;
            if (player != null) return true;
            var go = GameObject.Find("Player");
            player = go != null ? go.GetComponent<TopDownPlayerController>() : null;
            return player != null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGame()
        {
            if (bootstrapped) return;
            bootstrapped = true;

            if (UnityEngine.Object.FindObjectOfType<GameBootstrap>(true) != null) return;

            var content = CreateDefaultContent();

            var game = new GameObject("Game");
            var inventory = game.AddComponent<Inventory>();
            var quests = game.AddComponent<QuestSystem>();
            var encyclopedia = game.AddComponent<FishEncyclopedia>();
            var weather = game.AddComponent<WeatherSystem>();
            var clock = game.AddComponent<GameClock>();
            var save = game.AddComponent<SaveSystem>();
            var fishing = game.AddComponent<FishingManager>();
            game.AddComponent<GameBootstrap>();
            game.AddComponent<OnGuiHud>();

            fishing.SetLoadout(content.basicRod, content.wormBait);

            var player = new GameObject("Player");
            player.transform.position = new Vector3(-2f, 5f, -1f);
            var playerController = player.AddComponent<TopDownPlayerController>();
            playerRef = playerController;
            player.AddComponent<PlayerInteractor>();
            var groundFollower = player.AddComponent<GroundFollower>();
            var playerBeacon = player.AddComponent<PlayerBeacon>();
            playerBeacon.SetColor(new Color(0.2f, 1f, 0.75f, 1f));
            CreateAlwaysVisibleSilhouette(player.transform, new Color(0.2f, 1f, 0.75f, 1f), "PlayerSilhouette");
            AddHumanoidVisual(player.transform, HumanoidStyle.Vendor);

            var anchor = Vector3.zero;
            var waterBounds = default(Bounds);
            if (TryFindWaterBounds(out waterBounds))
            {
                anchor = waterBounds.center;
                anchor.y = 0f;
            }

            var fishingBank = FindFishingBank(anchor, waterBounds, groundFollower);
            var centralHub = FindCentralSpawn(anchor, out var walkableBounds);
            player.transform.position = centralHub;
            PlaceOnWalkable(player.transform, groundFollower);

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 200f;
            }

            var follow = cam.GetComponent<FollowCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<FollowCamera>();
            follow.SetTarget(player.transform);
            follow.SnapNow();
            if (cam.GetComponent<CameraStartupFocus>() == null) cam.gameObject.AddComponent<CameraStartupFocus>();

            var modeSwitcher = cam.GetComponent<ControlModeSwitcher>();
            if (modeSwitcher == null) modeSwitcher = cam.gameObject.AddComponent<ControlModeSwitcher>();
            modeSwitcher.Initialize(playerController, follow);

            var pier = CreateFishingPier(fishingBank, anchor);
            SnapToGround(pier);

            var spotGo = new GameObject("FishingSpot");
            spotGo.transform.position = fishingBank + new Vector3(0.6f, 0f, 0.4f);
            var spot = spotGo.AddComponent<FishingSpot>();
            spot.SetInteractionName("开始钓鱼");
            spot.Initialize(content.spot, fishing);
            SnapToGround(spotGo.transform);
            if (showDebugMarkers) CreateMarker(spotGo.transform, new Color(0.2f, 0.7f, 1f, 1f), "钓点");

            var boardGo = new GameObject("QuestBoard");
            boardGo.transform.position = fishingBank + new Vector3(-4.2f, 0f, 1.6f);
            var board = boardGo.AddComponent<QuestBoard>();
            board.SetInteractionName("查看委托板");
            board.SetAvailableQuests(content.quests);
            SnapToGround(boardGo.transform);
            if (showDebugMarkers) CreateMarker(boardGo.transform, new Color(1f, 0.75f, 0.2f, 1f), "委托");

            var vendorGo = new GameObject("Vendor");
            vendorGo.transform.position = GetEdgeVendorPosition(centralHub, walkableBounds);
            var vendor = vendorGo.AddComponent<NpcVendor>();
            vendor.SetInteractionName("与商人交易");
            vendor.SetCatalog(content.rods, content.baits);
            var vendorBeacon = vendorGo.AddComponent<PlayerBeacon>();
            vendorBeacon.SetColor(new Color(1f, 0.45f, 0.2f, 1f));
            CreateAlwaysVisibleSilhouette(vendorGo.transform, new Color(1f, 0.45f, 0.2f, 1f), "VendorSilhouette");
            AddHumanoidVisual(vendorGo.transform, HumanoidStyle.Vendor);
            PlaceOnWalkable(vendorGo.transform, groundFollower);
            if (showDebugMarkers) CreateMarker(vendorGo.transform, new Color(1f, 0.4f, 0.4f, 1f), "商人");

            var hub = centralHub;
            player.transform.position = hub + new Vector3(0.6f, 0f, -0.3f);
            PlaceOnWalkable(player.transform, groundFollower);
            follow.SetTarget(player.transform);
            follow.SnapNow();

            pier.position = hub + new Vector3(3.2f, 0f, 0.9f);
            PlaceOnWalkable(pier, groundFollower);
            var pierDir = anchor - pier.position;
            pierDir.y = 0f;
            if (pierDir.sqrMagnitude < 0.01f) pierDir = Vector3.right;
            pier.forward = pierDir.normalized;

            spotGo.transform.position = pier.position + pier.forward * 1.4f;
            PlaceOnWalkable(spotGo.transform, groundFollower);
            spotGo.transform.forward = pier.forward;

            boardGo.transform.position = hub + new Vector3(-1.8f, 0f, 1.6f);
            PlaceOnWalkable(boardGo.transform, groundFollower);

            var pickupCoins = new GameObject("Pickup_Coins");
            pickupCoins.transform.position = fishingBank + new Vector3(-4.4f, 0f, -2.8f);
            var coins = pickupCoins.AddComponent<SimplePickup>();
            coins.SetInteractionName("拾取金币");
            coins.Initialize(SimplePickup.PickupType.Coins, "", 30);
            pickupCoins.transform.position = hub + new Vector3(-1.2f, 0f, -1.6f);
            PlaceOnWalkable(pickupCoins.transform, groundFollower);
            if (showDebugMarkers) CreateMarker(pickupCoins.transform, new Color(1f, 0.9f, 0.1f, 1f), "金币");

            var pickupBait = new GameObject("Pickup_Bait");
            pickupBait.transform.position = fishingBank + new Vector3(-3.3f, 0f, -3.2f);
            var bait = pickupBait.AddComponent<SimplePickup>();
            bait.SetInteractionName("拾取鱼饵");
            bait.Initialize(SimplePickup.PickupType.Item, "bait_worm", 6);
            pickupBait.transform.position = hub + new Vector3(-0.2f, 0f, -1.9f);
            PlaceOnWalkable(pickupBait.transform, groundFollower);
            if (showDebugMarkers) CreateMarker(pickupBait.transform, new Color(0.7f, 1f, 0.6f, 1f), "鱼饵");

            inventory.AddCoins(60);
            inventory.AddItem("bait_worm", 12);
            inventory.AddItem("bait_bread", 6);

            save.Initialize(inventory, encyclopedia, quests, weather, clock);
            save.TryLoad();

            var fishingPresentation = game.AddComponent<CyberFishing.Fishing.FishingPresentation>();
            fishingPresentation.Initialize(playerController, player.transform, pier, spotGo.transform, fishing);
        }

        private static Vector3 FindFishingBank(Vector3 waterCenter, Bounds waterBounds, GroundFollower groundFollower)
        {
            if (groundFollower != null) groundFollower.RebuildCandidates();

            var candidates = new List<Vector3>(12);
            if (waterBounds.size.sqrMagnitude > 0.01f)
            {
                var e = waterBounds.extents;
                var m = 1.6f;
                candidates.Add(waterCenter + new Vector3(-e.x - m, 0f, 0f));
                candidates.Add(waterCenter + new Vector3(e.x + m, 0f, 0f));
                candidates.Add(waterCenter + new Vector3(0f, 0f, -e.z - m));
                candidates.Add(waterCenter + new Vector3(0f, 0f, e.z + m));
                candidates.Add(waterCenter + new Vector3(-e.x - m, 0f, -e.z - m));
                candidates.Add(waterCenter + new Vector3(-e.x - m, 0f, e.z + m));
                candidates.Add(waterCenter + new Vector3(e.x + m, 0f, -e.z - m));
                candidates.Add(waterCenter + new Vector3(e.x + m, 0f, e.z + m));
            }
            else
            {
                candidates.Add(waterCenter + new Vector3(-8f, 0f, 0f));
                candidates.Add(waterCenter + new Vector3(8f, 0f, 0f));
                candidates.Add(waterCenter + new Vector3(0f, 0f, -8f));
                candidates.Add(waterCenter + new Vector3(0f, 0f, 8f));
            }

            for (var i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                c.y = 50f;
                if (groundFollower != null && groundFollower.TryGetGroundY(c, out var y))
                {
                    return new Vector3(c.x, y, c.z);
                }
            }

            if (TryFindNearestWalkableTo(waterCenter, out var walkable))
            {
                return walkable;
            }

            return new Vector3(waterCenter.x, 0f, waterCenter.z);
        }

        private static Vector3 FindCentralSpawn(Vector3 fallback, out Bounds bounds)
        {
            if (TryFindWalkableBounds(out bounds))
            {
                var center = bounds.center;
                center.y = 0f;
                if (TryFindNearestWalkableTo(center, out var walkable)) return walkable;
                return center;
            }
            bounds = default;
            if (TryFindNearestWalkableTo(fallback, out var walkable2)) return walkable2;
            return fallback;
        }

        private static bool TryFindWalkableBounds(out Bounds bounds)
        {
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            var found = false;
            bounds = default;

            for (var i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var n = r.gameObject.name;
                if (string.IsNullOrWhiteSpace(n)) continue;
                var ln = n.ToLowerInvariant();
                if (ln.Contains("water")) continue;
                if (!(ln.Contains("tile") || ln.Contains("stairs") || ln.Contains("bridge") || ln.Contains("ground") || ln.Contains("path"))) continue;

                if (!found)
                {
                    bounds = r.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return found;
        }

        private static Vector3 GetEdgeVendorPosition(Vector3 fallbackCenter, Bounds bounds)
        {
            if (bounds.size.sqrMagnitude < 0.01f)
            {
                return fallbackCenter + new Vector3(10f, 0f, 10f);
            }

            var margin = 4.5f;
            var x = bounds.max.x - margin;
            var z = bounds.min.z + margin;
            return new Vector3(x, 0f, z);
        }

        private static bool TryFindNearestWalkableTo(Vector3 target, out Vector3 pos)
        {
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            var best = float.PositiveInfinity;
            pos = default;
            var found = false;

            for (var i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;

                var n = r.gameObject.name;
                if (string.IsNullOrWhiteSpace(n)) continue;
                var ln = n.ToLowerInvariant();
                if (ln.Contains("water")) continue;
                if (!(ln.Contains("tile") || ln.Contains("stairs") || ln.Contains("bridge") || ln.Contains("ground") || ln.Contains("path"))) continue;

                var b = r.bounds;
                var area = b.size.x * b.size.z;
                if (area < 0.4f) continue;

                var dx = b.center.x - target.x;
                var dz = b.center.z - target.z;
                var d = dx * dx + dz * dz;
                if (d >= best) continue;

                best = d;
                pos = new Vector3(b.center.x, b.max.y, b.center.z);
                found = true;
            }

            return found;
        }

        private static void SnapPlayerToGround(Transform player, GroundFollower groundFollower)
        {
            if (player == null || groundFollower == null) return;
            var p = player.position;
            p.y = 50f;
            if (!groundFollower.TryGetGroundY(p, out var y)) return;
            player.position = new Vector3(player.position.x, y, player.position.z);
        }

        private static void PlaceOnWalkable(Transform t, GroundFollower groundFollower)
        {
            if (t == null || groundFollower == null) return;
            var p = t.position;
            p.y = 50f;
            if (groundFollower.TryGetGroundY(p, out var y))
            {
                t.position = new Vector3(t.position.x, y, t.position.z);
                return;
            }

            var basePos = t.position;
            var step = 0.85f;
            for (var ring = 1; ring <= 6; ring++)
            {
                var r = ring * step;
                for (var i = 0; i < 16; i++)
                {
                    var a = (i / 16f) * Mathf.PI * 2f;
                    var cand = new Vector3(basePos.x + Mathf.Cos(a) * r, 50f, basePos.z + Mathf.Sin(a) * r);
                    if (!groundFollower.TryGetGroundY(cand, out y)) continue;
                    t.position = new Vector3(cand.x, y, cand.z);
                    return;
                }
            }
        }

        private static void SnapToGround(Transform t)
        {
            var gf = UnityEngine.Object.FindObjectOfType<GroundFollower>(false);
            if (gf == null) return;
            var p = t.position;
            p.y = 50f;
            if (!gf.TryGetGroundY(p, out var y)) return;
            t.position = new Vector3(t.position.x, y, t.position.z);
        }

        private static bool TryFindWaterBounds(out Bounds bounds)
        {
            bounds = default;
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            var found = false;
            var bestArea = 0f;

            for (var i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var name = r.gameObject.name;
                if (IsWaterRenderer(name, r.sharedMaterials))
                {
                    var b = r.bounds;
                    var area = b.size.x * b.size.z;
                    if (!found || area > bestArea)
                    {
                        found = true;
                        bestArea = area;
                        bounds = b;
                    }
                }
            }

            if (!found)
            {
                bounds = default;
                return false;
            }

            return true;
        }

        private static bool IsWaterRenderer(string objectName, Material[] materials)
        {
            if (!string.IsNullOrWhiteSpace(objectName) && objectName.ToLowerInvariant().Contains("water")) return true;
            if (materials == null) return false;
            for (var i = 0; i < materials.Length; i++)
            {
                var mat = materials[i];
                if (mat == null) continue;
                var matName = mat.name;
                if (string.IsNullOrWhiteSpace(matName)) continue;
                if (matName.ToLowerInvariant().Contains("water")) return true;
            }
            return false;
        }

        private static Transform CreateFishingPier(Vector3 bankPos, Vector3 waterCenter)
        {
            var root = new GameObject("FishingPier");
            root.transform.position = bankPos;

            var dir = waterCenter - bankPos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.right;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            root.transform.rotation = rot;

            var wood = new Color(0.45f, 0.30f, 0.18f, 1f);
            var rope = new Color(0.75f, 0.70f, 0.55f, 1f);
            var metal = new Color(0.15f, 0.18f, 0.22f, 1f);

            for (var i = 0; i < 6; i++)
            {
                CreatePropPrimitive(root.transform, PrimitiveType.Cube, $"Plank_{i}", new Vector3(0.5f + i * 0.45f, 0.06f, 0f), new Vector3(0.42f, 0.10f, 0.9f), wood);
            }

            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Post_L", new Vector3(0.2f, 0.35f, -0.38f), new Vector3(0.12f, 0.7f, 0.12f), wood);
            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Post_R", new Vector3(0.2f, 0.35f, 0.38f), new Vector3(0.12f, 0.7f, 0.12f), wood);
            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Post2_L", new Vector3(2.35f, 0.35f, -0.38f), new Vector3(0.12f, 0.7f, 0.12f), wood);
            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Post2_R", new Vector3(2.35f, 0.35f, 0.38f), new Vector3(0.12f, 0.7f, 0.12f), wood);

            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Rope_L", new Vector3(1.25f, 0.46f, -0.38f), new Vector3(0.04f, 2.15f, 0.04f), rope, Quaternion.Euler(0f, 0f, 90f));
            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Rope_R", new Vector3(1.25f, 0.46f, 0.38f), new Vector3(0.04f, 2.15f, 0.04f), rope, Quaternion.Euler(0f, 0f, 90f));

            CreatePropPrimitive(root.transform, PrimitiveType.Cylinder, "Bucket", new Vector3(-0.4f, 0.12f, 0.25f), new Vector3(0.22f, 0.18f, 0.22f), metal);
            CreatePropPrimitive(root.transform, PrimitiveType.Cube, "Crate", new Vector3(-0.55f, 0.14f, -0.28f), new Vector3(0.32f, 0.28f, 0.32f), wood);
            return root.transform;
        }

        private static void CreatePropPrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Color color)
        {
            CreatePropPrimitive(parent, type, name, localPos, localScale, color, Quaternion.identity);
        }

        private static void CreatePropPrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Color color, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            var components = go.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;
                var tn = c.GetType().Name;
                if (!tn.EndsWith("Collider", StringComparison.Ordinal)) continue;
                UnityEngine.Object.Destroy(c);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = CreateUnlitMaterial(color);
        }

        private static void CreateAlwaysVisibleSilhouette(Transform parent, Color color, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(0.55f, 1.0f, 0.55f);

            var components = go.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;
                var tn = c.GetType().Name;
                if (!tn.EndsWith("Collider", StringComparison.Ordinal)) continue;
                UnityEngine.Object.Destroy(c);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = CreateUnlitMaterial(color);
        }

        private static void CreateMarker(Transform parent, Color color, string name)
        {
            var marker = CreateQuad(parent, name, new Vector3(0f, 1.2f, 0f), new Vector2(0.8f, 0.8f), color);
            marker.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }

        private enum HumanoidStyle
        {
            Player = 0,
            Vendor = 1
        }

        private static void AddHumanoidVisual(Transform target, HumanoidStyle style)
        {
            var root = new GameObject("Visual");
            root.transform.SetParent(target);
            root.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * 1.6f;
            root.AddComponent<CyberFishing.Player.HumanoidRig>();

            var skin = style == HumanoidStyle.Player ? new Color(1f, 0.86f, 0.74f, 1f) : new Color(0.97f, 0.84f, 0.72f, 1f);
            var shirt = style == HumanoidStyle.Player ? new Color(0.2f, 0.45f, 0.95f, 1f) : new Color(0.75f, 0.3f, 0.2f, 1f);
            var pants = style == HumanoidStyle.Player ? new Color(0.1f, 0.12f, 0.16f, 1f) : new Color(0.16f, 0.14f, 0.1f, 1f);
            var accent = style == HumanoidStyle.Player ? new Color(0.9f, 0.9f, 0.95f, 1f) : new Color(0.95f, 0.8f, 0.2f, 1f);

            CreatePrimitivePart(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(0.35f, 0.55f, 0.25f), shirt);
            CreatePrimitivePart(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.35f, 0f), new Vector3(0.26f, 0.26f, 0.26f), skin);

            CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Leg_L", new Vector3(-0.09f, 0.55f, 0f), new Vector3(0.12f, 0.34f, 0.12f), pants);
            CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Leg_R", new Vector3(0.09f, 0.55f, 0f), new Vector3(0.12f, 0.34f, 0.12f), pants);

            CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Arm_L", new Vector3(-0.26f, 0.98f, 0f), new Vector3(0.10f, 0.34f, 0.10f), accent);
            CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Arm_R", new Vector3(0.26f, 0.98f, 0f), new Vector3(0.10f, 0.34f, 0.10f), accent);

            if (style == HumanoidStyle.Player)
            {
                CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Backpack", new Vector3(0f, 0.95f, -0.16f), new Vector3(0.22f, 0.30f, 0.10f), new Color(0.2f, 0.6f, 0.25f, 1f));
                CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "Cap", new Vector3(0f, 1.48f, 0f), new Vector3(0.30f, 0.08f, 0.30f), new Color(0.1f, 0.1f, 0.1f, 1f));
            }
            else
            {
                CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "HatBrim", new Vector3(0f, 1.48f, 0f), new Vector3(0.40f, 0.03f, 0.40f), new Color(0.1f, 0.1f, 0.1f, 1f));
                CreatePrimitivePart(root.transform, PrimitiveType.Cylinder, "HatTop", new Vector3(0f, 1.60f, 0f), new Vector3(0.26f, 0.18f, 0.26f), new Color(0.1f, 0.1f, 0.1f, 1f));
                CreatePrimitivePart(root.transform, PrimitiveType.Cube, "Apron", new Vector3(0f, 0.88f, 0.13f), new Vector3(0.30f, 0.40f, 0.06f), new Color(0.85f, 0.85f, 0.85f, 1f));
            }
        }

        private static void CreatePrimitivePart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;

            var components = go.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;
                var tn = c.GetType().Name;
                if (!tn.EndsWith("Collider", StringComparison.Ordinal)) continue;
                UnityEngine.Object.Destroy(c);
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = CreateUnlitMaterial(color);
        }

        private static GameObject CreateQuad(Transform parent, string name, Vector3 position, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = position;

            var mesh = new Mesh();
            var halfX = size.x * 0.5f;
            var halfZ = size.y * 0.5f;

            mesh.vertices = new[]
            {
                new Vector3(-halfX, 0f, -halfZ),
                new Vector3(-halfX, 0f, halfZ),
                new Vector3(halfX, 0f, halfZ),
                new Vector3(halfX, 0f, -halfZ)
            };

            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };

            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = CreateUnlitMaterial(color);
            return go;
        }

        private static Material CreateUnlitMaterial(Color color)
        {
            var shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Hidden/InternalErrorShader");
            var mat = new Material(shader);
            if (mat.HasProperty("_Color")) mat.color = color;
            return mat;
        }

        private sealed class DefaultContent
        {
            public FishingSpotDefinition spot;
            public RodDefinition basicRod;
            public BaitDefinition wormBait;
            public List<RodDefinition> rods;
            public List<BaitDefinition> baits;
            public List<QuestDefinition> quests;
        }

        private static DefaultContent CreateDefaultContent()
        {
            var fishCarp = ScriptableObject.CreateInstance<FishDefinition>();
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

            var fishCatfish = ScriptableObject.CreateInstance<FishDefinition>();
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

            var fishKoi = ScriptableObject.CreateInstance<FishDefinition>();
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

            var fishBoot = ScriptableObject.CreateInstance<FishDefinition>();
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

            var spot = ScriptableObject.CreateInstance<FishingSpotDefinition>();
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

            var rodBasic = ScriptableObject.CreateInstance<RodDefinition>();
            rodBasic.displayName = "木质鱼竿";
            rodBasic.reelPower = 1.0f;
            rodBasic.control = 1.0f;
            rodBasic.lineStrength = 35f;
            rodBasic.price = 60;
            rodBasic.EnsureId();

            var rodPro = ScriptableObject.CreateInstance<RodDefinition>();
            rodPro.displayName = "复合鱼竿";
            rodPro.reelPower = 1.5f;
            rodPro.control = 1.35f;
            rodPro.lineStrength = 55f;
            rodPro.price = 180;
            rodPro.EnsureId();

            var rodHeavy = ScriptableObject.CreateInstance<RodDefinition>();
            rodHeavy.displayName = "重型鱼竿";
            rodHeavy.reelPower = 1.15f;
            rodHeavy.control = 1.0f;
            rodHeavy.lineStrength = 75f;
            rodHeavy.price = 260;
            rodHeavy.EnsureId();

            var baitWorm = ScriptableObject.CreateInstance<BaitDefinition>();
            baitWorm.displayName = "蚯蚓";
            baitWorm.tag = BaitTag.Worm;
            baitWorm.biteRateMultiplier = 1.0f;
            baitWorm.price = 4;
            baitWorm.inventoryItemId = "bait_worm";
            baitWorm.EnsureId();

            var baitBread = ScriptableObject.CreateInstance<BaitDefinition>();
            baitBread.displayName = "面包团";
            baitBread.tag = BaitTag.Bread;
            baitBread.biteRateMultiplier = 1.15f;
            baitBread.price = 6;
            baitBread.inventoryItemId = "bait_bread";
            baitBread.EnsureId();

            var baitMinnow = ScriptableObject.CreateInstance<BaitDefinition>();
            baitMinnow.displayName = "小鱼饵";
            baitMinnow.tag = BaitTag.Minnow;
            baitMinnow.biteRateMultiplier = 0.95f;
            baitMinnow.price = 10;
            baitMinnow.inventoryItemId = "bait_minnow";
            baitMinnow.EnsureId();

            var baitShiny = ScriptableObject.CreateInstance<BaitDefinition>();
            baitShiny.displayName = "闪亮饵";
            baitShiny.tag = BaitTag.Shiny;
            baitShiny.biteRateMultiplier = 0.75f;
            baitShiny.price = 25;
            baitShiny.inventoryItemId = "bait_shiny";
            baitShiny.EnsureId();

            var q1 = ScriptableObject.CreateInstance<QuestDefinition>();
            q1.title = "新手委托：鲤鱼一条";
            q1.description = "先从容易的开始。捕获 1 条鲤鱼。";
            q1.rewardCoins = 25;
            q1.objectives = new List<QuestObjective>
            {
                new QuestObjective { type = QuestObjectiveType.CatchFish, fish = fishCarp, targetCount = 1 }
            };
            q1.EnsureId();

            var q2 = ScriptableObject.CreateInstance<QuestDefinition>();
            q2.title = "委托：夜钓鲶鱼";
            q2.description = "黄昏到清晨更容易遇到。捕获 2 条鲶鱼。";
            q2.rewardCoins = 90;
            q2.objectives = new List<QuestObjective>
            {
                new QuestObjective { type = QuestObjectiveType.CatchFish, fish = fishCatfish, targetCount = 2 }
            };
            q2.EnsureId();

            var q3 = ScriptableObject.CreateInstance<QuestDefinition>();
            q3.title = "委托：积累资金";
            q3.description = "通过出售鱼获攒够金币。拥有 200 金币。";
            q3.rewardCoins = 60;
            q3.objectives = new List<QuestObjective>
            {
                new QuestObjective { type = QuestObjectiveType.EarnCoins, targetCoins = 200 }
            };
            q3.EnsureId();

            return new DefaultContent
            {
                spot = spot,
                basicRod = rodBasic,
                wormBait = baitWorm,
                rods = new List<RodDefinition> { rodBasic, rodPro, rodHeavy },
                baits = new List<BaitDefinition> { baitWorm, baitBread, baitMinnow, baitShiny },
                quests = new List<QuestDefinition> { q1, q2, q3 }
            };
        }
    }
}

