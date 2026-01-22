using System;
using CyberFishing.Core;
using CyberFishing.InventorySystem;
using CyberFishing.Quests;
using UnityEngine;

namespace CyberFishing.Fishing
{
    public sealed class FishingManager : MonoBehaviour
    {
        private enum State
        {
            Idle = 0,
            WaitingBite = 1,
            Hooked = 2,
            Result = 3
        }

        [Serializable]
        private sealed class PlayerLoadout
        {
            public RodDefinition rod;
            public BaitDefinition bait;
        }

        [SerializeField] private PlayerLoadout loadout = new PlayerLoadout();
        [SerializeField] private KeyCode reelKey = KeyCode.Space;
        [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

        [Header("Tuning")]
        [SerializeField] private Vector2 baseBiteTimeRange = new Vector2(2f, 7f);
        [SerializeField] private float hookWindowSeconds = 1.2f;
        [SerializeField] private float lineBreakSeconds = 0.35f;

        public bool IsBusy => state != State.Idle;

        private State state;
        private FishingSpot currentSpot;
        private FishDefinition hookedFish;
        private float biteTimer;
        private float hookTimer;
        private float stamina;
        private float tension;
        private float overTensionTimer;
        private string resultMessage;
        private FishCatchResult lastCatch;

        private void Awake()
        {
            state = State.Idle;
        }

        private void Update()
        {
            if (!GameContext.IsReady) return;

            if (Input.GetKeyDown(cancelKey))
            {
                RequestExit();
                return;
            }

            switch (state)
            {
                case State.WaitingBite:
                    UpdateWaiting();
                    break;
                case State.Hooked:
                    UpdateHooked();
                    break;
                case State.Result:
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0) || Input.GetKeyDown(cancelKey)) EndResult();
                    break;
            }
        }

        public bool TryStartFishing(FishingSpot spot)
        {
            if (spot == null) return false;
            if (state != State.Idle) return false;
            if (!GameContext.IsReady) return false;
            if (spot.Definition == null) return false;

            var hour = GameContext.Clock.Hour;
            var weather = GameContext.Weather.Current;
            if (!FishingRules.IsTimeAllowed(spot.Definition.allowedTimeRange, hour))
            {
                ShowResult("这个钓点在当前时间不可用");
                return false;
            }
            if (!FishingRules.IsWeatherAllowed(spot.Definition.allowedWeathers, weather))
            {
                ShowResult("这个钓点在当前天气不可用");
                return false;
            }

            currentSpot = spot;
            tension = 0f;
            overTensionTimer = 0f;
            lastCatch = default;
            hookedFish = null;

            var baitRate = GetBaitRateMultiplier();
            var wait = UnityEngine.Random.Range(baseBiteTimeRange.x, baseBiteTimeRange.y);
            biteTimer = Mathf.Max(0.5f, wait / Mathf.Max(0.1f, baitRate));

            hookTimer = 0f;
            state = State.WaitingBite;
            return true;
        }

        private float GetBaitRateMultiplier()
        {
            if (loadout?.bait == null) return 1f;
            return Mathf.Clamp(loadout.bait.biteRateMultiplier, 0.2f, 5f);
        }

        private BaitTag GetUsedBaitTag()
        {
            if (loadout?.bait == null) return BaitTag.None;
            return loadout.bait.tag;
        }

        private float GetRodControl()
        {
            if (loadout?.rod == null) return 1f;
            return Mathf.Clamp(loadout.rod.control, 0.2f, 5f);
        }

        private float GetRodLineStrength()
        {
            if (loadout?.rod == null) return 35f;
            return Mathf.Clamp(loadout.rod.lineStrength, 1f, 100f);
        }

        private float GetRodReelPower()
        {
            if (loadout?.rod == null) return 1f;
            return Mathf.Clamp(loadout.rod.reelPower, 0.2f, 5f);
        }

        private void UpdateWaiting()
        {
            biteTimer -= Time.deltaTime;
            if (biteTimer > 0f) return;

            hookedFish = RollFish(currentSpot.Definition);
            stamina = Mathf.Lerp(1.0f, 2.2f, Mathf.InverseLerp(0.2f, 3f, hookedFish != null ? hookedFish.difficulty : 1f));
            hookTimer = hookWindowSeconds;
            tension = 0.25f;
            state = State.Hooked;
        }

        private void UpdateHooked()
        {
            if (hookedFish == null)
            {
                Cancel("没有上钩");
                return;
            }

            hookTimer -= Time.deltaTime;
            var reeling = Input.GetKey(reelKey) || Input.GetMouseButton(0);

            var control = GetRodControl();
            var reelPower = GetRodReelPower();
            var strength = GetRodLineStrength();

            var fishPull = Mathf.PerlinNoise(Time.time * 1.2f, 0f) * 0.6f + 0.2f;
            fishPull *= hookedFish.difficulty;

            var tensionTarget = reeling ? (0.55f + 0.25f * fishPull) : (0.25f + 0.35f * fishPull);
            tension = Mathf.MoveTowards(tension, tensionTarget, (0.8f + 0.6f * control) * Time.deltaTime);

            var safeMin = 0.35f;
            var safeMax = 0.75f;

            var stable = tension >= safeMin && tension <= safeMax;
            var progressGain = 0f;

            if (reeling)
            {
                progressGain += (0.6f + reelPower) * Time.deltaTime;
                if (!stable) progressGain *= 0.4f;
            }

            if (!reeling)
            {
                progressGain -= 0.25f * fishPull * Time.deltaTime;
            }

            stamina -= Mathf.Max(0f, progressGain);
            stamina += 0.08f * fishPull * Time.deltaTime;
            stamina = Mathf.Clamp(stamina, 0f, 2.6f);

            var strengthFactor = Mathf.InverseLerp(15f, 80f, strength);
            var breakThreshold = Mathf.Lerp(0.88f, 0.98f, strengthFactor);

            if (tension > breakThreshold)
            {
                overTensionTimer += Time.deltaTime;
                if (overTensionTimer >= lineBreakSeconds)
                {
                    Cancel("鱼线断了");
                    return;
                }
            }
            else
            {
                overTensionTimer = Mathf.Max(0f, overTensionTimer - 2f * Time.deltaTime);
            }

            if (hookTimer <= 0f && !reeling)
            {
                Cancel("咬钩跑掉了");
                return;
            }

            if (stamina <= 0.05f)
            {
                LandFish(hookedFish);
            }
        }

        private FishDefinition RollFish(FishingSpotDefinition spot)
        {
            if (spot == null || spot.fish == null || spot.fish.Count == 0) return null;

            var hour = GameContext.Clock.Hour;
            var weather = GameContext.Weather.Current;
            var usedBait = GetUsedBaitTag();

            var total = 0f;
            for (var i = 0; i < spot.fish.Count; i++)
            {
                var entry = spot.fish[i];
                if (entry == null || entry.fish == null || entry.weight <= 0) continue;

                var w = (float)entry.weight;
                w *= FishingRules.WeatherPreferenceBonus(entry.fish.preferredWeathers, weather);
                w *= FishingRules.TimePreferenceBonus(entry.fish.preferredTimeRange, hour);
                w *= FishingRules.BaitPreferenceBonus(entry.fish.preferredBait, usedBait);
                total += Mathf.Max(0.01f, w);
            }

            if (total <= 0f) return spot.fish[UnityEngine.Random.Range(0, spot.fish.Count)].fish;

            var roll = UnityEngine.Random.value * total;
            var acc = 0f;

            for (var i = 0; i < spot.fish.Count; i++)
            {
                var entry = spot.fish[i];
                if (entry == null || entry.fish == null || entry.weight <= 0) continue;

                var w = (float)entry.weight;
                w *= FishingRules.WeatherPreferenceBonus(entry.fish.preferredWeathers, GameContext.Weather.Current);
                w *= FishingRules.TimePreferenceBonus(entry.fish.preferredTimeRange, GameContext.Clock.Hour);
                w *= FishingRules.BaitPreferenceBonus(entry.fish.preferredBait, usedBait);

                acc += Mathf.Max(0.01f, w);
                if (roll <= acc) return entry.fish;
            }

            return spot.fish[spot.fish.Count - 1].fish;
        }

        private void LandFish(FishDefinition fish)
        {
            if (fish == null)
            {
                Cancel("没有收获");
                return;
            }

            fish.EnsureId();

            var weight = UnityEngine.Random.Range(fish.minWeightKg, fish.maxWeightKg);
            var length = UnityEngine.Random.Range(fish.minLengthCm, fish.maxLengthCm);

            var sizeFactor = Mathf.Lerp(0.6f, 1.6f, Mathf.InverseLerp(fish.minWeightKg, fish.maxWeightKg, weight));
            var value = Mathf.RoundToInt(fish.baseValue * sizeFactor * Mathf.Lerp(0.9f, 1.2f, 1f / Mathf.Max(0.4f, fish.difficulty)));

            lastCatch = new FishCatchResult
            {
                fishId = fish.Id,
                fishName = fish.displayName,
                weightKg = weight,
                lengthCm = length,
                value = Mathf.Max(0, value)
            };

            GameContext.Inventory.RecordFishCatch(lastCatch.fishId, lastCatch.weightKg, lastCatch.lengthCm, lastCatch.value);
            GameContext.Encyclopedia.RegisterCatch(lastCatch.fishId, lastCatch.weightKg, lastCatch.lengthCm);
            GameContext.QuestSystem.NotifyFishCaught(lastCatch.fishId, lastCatch.value);

            ShowResult($"捕获：{lastCatch.fishName}  {lastCatch.weightKg:0.00}kg  {lastCatch.lengthCm:0}cm  价值{lastCatch.value}金币");
        }

        private void Cancel(string message)
        {
            lastCatch = default;
            hookedFish = null;
            currentSpot = null;
            ShowResult(message);
        }

        private void ShowResult(string message)
        {
            resultMessage = message;
            state = State.Result;
        }

        private void EndResult()
        {
            resultMessage = null;
            state = State.Idle;
        }

        public void RequestExit()
        {
            if (state == State.Idle) return;
            if (state == State.Result) EndResult();
            else Cancel("已取消");
        }

        public bool TryGetStatus(out FishingStatus status)
        {
            status = default;
            if (state == State.Idle) return false;

            status = new FishingStatus
            {
                state = state.ToString(),
                spotName = currentSpot != null && currentSpot.Definition != null ? currentSpot.Definition.displayName : "",
                tension = tension,
                stamina = stamina,
                hookTimer = hookTimer,
                biteTimer = biteTimer,
                resultMessage = resultMessage
            };
            return true;
        }

        public void SetLoadout(RodDefinition rod, BaitDefinition bait)
        {
            if (loadout == null) loadout = new PlayerLoadout();
            loadout.rod = rod;
            loadout.bait = bait;
        }

        public bool TryGetLastCatch(out FishCatchResult result)
        {
            result = lastCatch;
            return !string.IsNullOrWhiteSpace(result.fishId);
        }
    }

    [Serializable]
    public struct FishingStatus
    {
        public string state;
        public string spotName;
        public float tension;
        public float stamina;
        public float hookTimer;
        public float biteTimer;
        public string resultMessage;
    }

    [Serializable]
    public struct FishCatchResult
    {
        public string fishId;
        public string fishName;
        public float weightKg;
        public float lengthCm;
        public int value;
    }
}

