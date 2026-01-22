using System;
using CyberFishing.Player;
using UnityEngine;

namespace CyberFishing.Fishing
{
    public sealed class FishingPresentation : MonoBehaviour
    {
        [SerializeField] private float castDistance = 2.6f;
        [SerializeField] private float bobberHeight = 0.02f;

        private TopDownPlayerController playerController;
        private Transform player;
        private Transform pier;
        private Transform spot;
        private FishingManager fishing;

        private HumanoidRig rig;
        private Transform rodRoot;
        private Transform bobber;
        private Transform ripples;
        private LineRenderer line;

        private int phase;
        private float phaseTime;
        private Vector3 castTarget;
        private Quaternion baseArmRotL;
        private Quaternion baseArmRotR;

        private GameObject resultFish;
        private float resultFishTime;
        private Transform hookedFishShadow;
        private string lastShownFishName;

        public void Initialize(TopDownPlayerController playerController, Transform player, Transform pier, Transform spot, FishingManager fishing)
        {
            this.playerController = playerController;
            this.player = player;
            this.pier = pier;
            this.spot = spot;
            this.fishing = fishing;
        }

        private void Start()
        {
            if (player == null) player = FindObjectOfType<TopDownPlayerController>()?.transform;
            if (playerController == null) playerController = player != null ? player.GetComponent<TopDownPlayerController>() : null;
            if (fishing == null) fishing = FindObjectOfType<FishingManager>();
            if (spot == null) spot = FindObjectOfType<FishingSpot>()?.transform;
            if (pier == null) pier = GameObject.Find("FishingPier")?.transform;

            rig = player != null ? player.GetComponentInChildren<HumanoidRig>(true) : null;
            if (rig != null) rig.Refresh();

            if (rig != null)
            {
                baseArmRotL = rig.armL != null ? rig.armL.localRotation : Quaternion.identity;
                baseArmRotR = rig.armR != null ? rig.armR.localRotation : Quaternion.identity;
            }

            UpdateCastTarget();
            CreateRod();
            CreateBobberAndLine();
            SetFishingVisualsActive(false);
        }

        private void Update()
        {
            phaseTime += Time.deltaTime;

            var status = default(FishingStatus);
            var active = false;
            if (fishing != null) active = fishing.TryGetStatus(out status);
            if (!active)
            {
                phase = 0;
                phaseTime = 0f;
                SetFishingVisualsActive(false);
                RestorePlayerControl();
                UpdateResultFish(false, default);
                return;
            }

            var nextPhase = PhaseFromStatus(status.state);
            if (nextPhase != phase)
            {
                phase = nextPhase;
                phaseTime = 0f;
            }

            SetFishingVisualsActive(true);
            LockPlayerForFishing();
            UpdateCastTarget();
            UpdateLine(status);
            UpdatePose(status);
            UpdateBobber(status);
            UpdateResultFish(phase == 3, status);
            UpdateHookedFishShadow(phase == 2, status);
        }

        private static int PhaseFromStatus(string state)
        {
            if (string.Equals(state, "WaitingBite", StringComparison.Ordinal)) return 1;
            if (string.Equals(state, "Hooked", StringComparison.Ordinal)) return 2;
            if (string.Equals(state, "Result", StringComparison.Ordinal)) return 3;
            return 0;
        }

        private void LockPlayerForFishing()
        {
            if (playerController != null) playerController.enabled = false;
            if (player == null) return;
            var dir = castTarget - player.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                player.rotation = Quaternion.Slerp(player.rotation, rot, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }

        private void RestorePlayerControl()
        {
            if (playerController != null) playerController.enabled = true;
            if (rig == null) return;
            if (rig.armL != null) rig.armL.localRotation = baseArmRotL;
            if (rig.armR != null) rig.armR.localRotation = baseArmRotR;
        }

        private void UpdateCastTarget()
        {
            if (pier != null)
            {
                castTarget = pier.position + pier.forward * castDistance;
                castTarget.y = bobberHeight;
                return;
            }

            if (spot != null)
            {
                var dir = spot.forward;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.right;
                castTarget = spot.position + dir.normalized * castDistance;
                castTarget.y = bobberHeight;
                return;
            }

            if (player != null)
            {
                castTarget = player.position + player.forward * castDistance;
                castTarget.y = bobberHeight;
                return;
            }
        }

        private void SetFishingVisualsActive(bool active)
        {
            if (rodRoot != null) rodRoot.gameObject.SetActive(active);
            if (bobber != null) bobber.gameObject.SetActive(active);
            if (ripples != null) ripples.gameObject.SetActive(active);
            if (line != null) line.enabled = active;
        }

        private void CreateRod()
        {
            if (rig == null || rig.armR == null) return;

            rodRoot = new GameObject("Rod").transform;
            rodRoot.SetParent(rig.armR);
            rodRoot.localPosition = new Vector3(0.10f, -0.12f, 0.06f);
            rodRoot.localRotation = Quaternion.Euler(10f, -20f, 80f);
            rodRoot.localScale = Vector3.one;

            var wood = new Color(0.45f, 0.30f, 0.18f, 1f);
            var metal = new Color(0.15f, 0.18f, 0.22f, 1f);
            var lineColor = new Color(0.78f, 0.75f, 0.62f, 1f);

            CreatePart(rodRoot, PrimitiveType.Cylinder, "RodShaft", new Vector3(0.45f, 0.10f, 0f), new Vector3(0.04f, 0.55f, 0.04f), wood, Quaternion.Euler(0f, 0f, 90f));
            CreatePart(rodRoot, PrimitiveType.Cylinder, "Handle", new Vector3(0.08f, 0.08f, 0f), new Vector3(0.06f, 0.20f, 0.06f), new Color(0.12f, 0.12f, 0.12f, 1f), Quaternion.Euler(0f, 0f, 90f));
            CreatePart(rodRoot, PrimitiveType.Cylinder, "Reel", new Vector3(0.16f, 0.02f, -0.05f), new Vector3(0.08f, 0.04f, 0.08f), metal, Quaternion.Euler(0f, 0f, 90f));
            CreatePart(rodRoot, PrimitiveType.Sphere, "Tip", new Vector3(0.98f, 0.12f, 0f), new Vector3(0.05f, 0.05f, 0.05f), lineColor);
        }

        private void CreateBobberAndLine()
        {
            var bob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bob.name = "Bobber";
            bobber = bob.transform;
            bobber.position = castTarget;
            bobber.localScale = Vector3.one * 0.14f;
            RemoveColliders(bob);
            SetColor(bob, new Color(0.95f, 0.25f, 0.2f, 1f));

            var rip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rip.name = "Ripples";
            ripples = rip.transform;
            ripples.position = castTarget;
            ripples.localScale = new Vector3(0.55f, 0.02f, 0.55f);
            RemoveColliders(rip);
            SetColor(rip, new Color(0.8f, 0.9f, 1f, 0.25f));

            var lrGo = new GameObject("FishingLine");
            line = lrGo.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.widthMultiplier = 0.025f;
            line.material = new Material(FindAnyShader("Sprites/Default", "Unlit/Color", "Standard"));
            line.startColor = new Color(0.8f, 0.78f, 0.65f, 1f);
            line.endColor = new Color(0.8f, 0.78f, 0.65f, 1f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        private void UpdateLine(FishingStatus status)
        {
            if (line == null || bobber == null) return;
            var origin = player != null ? player.position + new Vector3(0.12f, 1.1f, 0.06f) : castTarget + Vector3.up * 1.5f;
            if (rig != null && rig.armR != null) origin = rig.armR.position + rig.armR.right * 0.12f + Vector3.up * 0.05f;
            line.SetPosition(0, origin);
            line.SetPosition(1, bobber.position);

            var t = Mathf.Clamp01(status.tension);
            line.widthMultiplier = Mathf.Lerp(0.02f, 0.035f, t);
        }

        private void UpdateBobber(FishingStatus status)
        {
            if (bobber == null || ripples == null) return;
            var p = castTarget;
            var wave = Mathf.Sin(Time.time * 2.2f) * 0.03f;
            var tensionDip = Mathf.Lerp(0.02f, 0.15f, Mathf.Clamp01((status.tension - 0.55f) * 1.8f));
            var hooked = phase == 2;

            if (phase == 1)
            {
                var cast01 = Mathf.Clamp01(phaseTime / 0.35f);
                var arc = Mathf.Sin(cast01 * Mathf.PI) * 0.35f;
                bobber.position = Vector3.Lerp(player != null ? player.position + Vector3.up * 1.2f : p, p, cast01) + Vector3.up * arc;
            }
            else
            {
                bobber.position = p + new Vector3(0f, bobberHeight + wave - (hooked ? tensionDip : 0f), 0f);
            }

            var s = 0.55f + 0.25f * Mathf.Sin(Time.time * 1.4f);
            if (hooked) s += 0.20f * Mathf.Sin(Time.time * 6.0f);
            ripples.position = new Vector3(bobber.position.x, bobberHeight, bobber.position.z);
            ripples.localScale = new Vector3(0.50f, 0.02f, 0.50f) * Mathf.Clamp(s, 0.35f, 0.95f);
        }

        private void UpdatePose(FishingStatus status)
        {
            if (rig == null) return;

            var isReeling = phase == 2 && (Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0));
            var t = Mathf.Clamp01(status.tension);

            if (rig.armR != null)
            {
                var target = baseArmRotR * Quaternion.Euler(-15f - 25f * t, 0f, 20f);
                if (phase == 1)
                {
                    var cast = Mathf.Clamp01(phaseTime / 0.35f);
                    target = baseArmRotR * Quaternion.Euler(-70f * cast, 0f, 25f);
                }
                if (isReeling) target *= Quaternion.Euler(-10f * Mathf.Sin(Time.time * 10f), 0f, 0f);
                rig.armR.localRotation = Quaternion.Slerp(rig.armR.localRotation, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
            }

            if (rig.armL != null)
            {
                var target = baseArmRotL * Quaternion.Euler(-10f - 12f * t, 0f, -10f);
                if (phase == 1)
                {
                    var cast = Mathf.Clamp01(phaseTime / 0.35f);
                    target = baseArmRotL * Quaternion.Euler(-40f * cast, 0f, -12f);
                }
                if (isReeling) target *= Quaternion.Euler(-6f * Mathf.Sin(Time.time * 10f + 1f), 0f, 0f);
                rig.armL.localRotation = Quaternion.Slerp(rig.armL.localRotation, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
            }

            if (rodRoot != null)
            {
                var bend = Mathf.Lerp(0f, 18f, Mathf.Clamp01((t - 0.45f) * 1.8f));
                if (isReeling) bend += 4f * Mathf.Sin(Time.time * 10f);
                rodRoot.localRotation = Quaternion.Slerp(rodRoot.localRotation, Quaternion.Euler(10f - bend, -20f, 80f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
        }

        private void UpdateResultFish(bool show, FishingStatus status)
        {
            if (!show)
            {
                if (resultFish != null) Destroy(resultFish);
                resultFish = null;
                resultFishTime = 0f;
                lastShownFishName = null;
                return;
            }

            var fishName = GetResultFishName(status);
            if (resultFish == null || fishName != lastShownFishName)
            {
                if (resultFish != null) Destroy(resultFish);
                resultFish = CreateFishModel(fishName);
                resultFishTime = 0f;
                lastShownFishName = fishName;
            }

            resultFishTime += Time.deltaTime;
            var basePos = pier != null ? pier.position + pier.forward * 0.8f + Vector3.up * 1.2f : castTarget + Vector3.up * 1.2f;
            resultFish.transform.position = basePos + Vector3.up * (0.15f * Mathf.Sin(resultFishTime * 3f));
            resultFish.transform.rotation = Quaternion.Euler(10f, resultFishTime * 120f, 0f);
        }

        private string GetResultFishName(FishingStatus status)
        {
            if (fishing != null && fishing.TryGetLastCatch(out var catchResult) && !string.IsNullOrWhiteSpace(catchResult.fishName))
            {
                return catchResult.fishName;
            }
            return GetFishNameFromResult(status.resultMessage);
        }

        private static string GetFishNameFromResult(string resultMessage)
        {
            if (string.IsNullOrWhiteSpace(resultMessage)) return null;
            const string prefix = "捕获：";
            var idx = resultMessage.IndexOf(prefix, StringComparison.Ordinal);
            if (idx < 0) return null;
            var start = idx + prefix.Length;
            var end = resultMessage.IndexOf("  ", start, StringComparison.Ordinal);
            if (end < 0) end = resultMessage.Length;
            if (end <= start) return null;
            return resultMessage.Substring(start, end - start).Trim();
        }

        private void UpdateHookedFishShadow(bool show, FishingStatus status)
        {
            if (!show)
            {
                if (hookedFishShadow != null) Destroy(hookedFishShadow.gameObject);
                hookedFishShadow = null;
                return;
            }

            if (hookedFishShadow == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "HookedFishShadow";
                hookedFishShadow = go.transform;
                hookedFishShadow.localScale = new Vector3(0.55f, 0.10f, 0.22f);
                RemoveColliders(go);
                SetColor(go, new Color(0f, 0f, 0f, 0.25f));
            }

            var t = Mathf.Clamp01(status.tension);
            var swirl = 0.25f + 0.25f * Mathf.Sin(Time.time * 2.2f);
            var radius = Mathf.Lerp(0.25f, 0.85f, t);
            var basePos = bobber != null ? new Vector3(bobber.position.x, bobberHeight, bobber.position.z) : new Vector3(castTarget.x, bobberHeight, castTarget.z);
            hookedFishShadow.position = basePos + new Vector3(Mathf.Cos(Time.time * 3.2f) * radius, -0.12f - 0.06f * swirl, Mathf.Sin(Time.time * 3.2f) * radius);
            hookedFishShadow.rotation = Quaternion.Euler(0f, Time.time * 180f, 0f);
        }

        private static GameObject CreateFishModel(string fishName)
        {
            var bodyColor = new Color(0.45f, 0.70f, 0.85f, 1f);
            var stripe = new Color(0.2f, 0.35f, 0.55f, 1f);
            var belly = new Color(0.95f, 0.95f, 0.92f, 1f);

            if (fishName == "鲤鱼") { bodyColor = new Color(0.55f, 0.75f, 0.55f, 1f); stripe = new Color(0.25f, 0.45f, 0.25f, 1f); }
            if (fishName == "鲶鱼") { bodyColor = new Color(0.35f, 0.35f, 0.40f, 1f); stripe = new Color(0.18f, 0.18f, 0.20f, 1f); }
            if (fishName == "金色锦鲤") { bodyColor = new Color(0.95f, 0.70f, 0.18f, 1f); stripe = new Color(0.75f, 0.40f, 0.12f, 1f); }
            if (fishName == "破靴子") { bodyColor = new Color(0.35f, 0.25f, 0.20f, 1f); stripe = new Color(0.2f, 0.15f, 0.12f, 1f); }

            var root = new GameObject("Fish");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(root.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            body.transform.localScale = new Vector3(0.45f, 0.22f, 0.22f);
            RemoveColliders(body);
            SetColor(body, bodyColor);

            var bellyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bellyGo.transform.SetParent(root.transform);
            bellyGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            bellyGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bellyGo.transform.localScale = new Vector3(0.40f, 0.18f, 0.18f);
            RemoveColliders(bellyGo);
            SetColor(bellyGo, belly);

            var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.transform.SetParent(root.transform);
            tail.transform.localPosition = new Vector3(0.35f, 0f, 0f);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            tail.transform.localScale = new Vector3(0.12f, 0.22f, 0.05f);
            RemoveColliders(tail);
            SetColor(tail, stripe);

            var fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fin.transform.SetParent(root.transform);
            fin.transform.localPosition = new Vector3(-0.05f, 0.12f, 0f);
            fin.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            fin.transform.localScale = new Vector3(0.10f, 0.08f, 0.02f);
            RemoveColliders(fin);
            SetColor(fin, stripe);

            var eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeL.transform.SetParent(root.transform);
            eyeL.transform.localPosition = new Vector3(-0.25f, 0.05f, -0.08f);
            eyeL.transform.localScale = Vector3.one * 0.04f;
            RemoveColliders(eyeL);
            SetColor(eyeL, Color.black);

            var eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeR.transform.SetParent(root.transform);
            eyeR.transform.localPosition = new Vector3(-0.25f, 0.05f, 0.08f);
            eyeR.transform.localScale = Vector3.one * 0.04f;
            RemoveColliders(eyeR);
            SetColor(eyeR, Color.black);

            root.transform.localScale = Vector3.one * 1.1f;
            return root;
        }

        private static void CreatePart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Color color)
        {
            CreatePart(parent, type, name, localPos, localScale, color, Quaternion.identity);
        }

        private static void CreatePart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Color color, Quaternion localRot)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            RemoveColliders(go);
            SetColor(go, color);
        }

        private static void RemoveColliders(GameObject go)
        {
            var components = go.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;
                var tn = c.GetType().Name;
                if (!tn.EndsWith("Collider", StringComparison.Ordinal)) continue;
                Destroy(c);
            }
        }

        private static void SetColor(GameObject go, Color color)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) return;
            var mat = new Material(FindAnyShader("Unlit/Color", "Sprites/Default", "Standard"));
            if (mat.HasProperty("_Color")) mat.color = color;
            mr.sharedMaterial = mat;
        }

        private static Shader FindAnyShader(string a, string b, string c)
        {
            var s = Shader.Find(a);
            if (s != null) return s;
            s = Shader.Find(b);
            if (s != null) return s;
            s = Shader.Find(c);
            return s != null ? s : Shader.Find("Hidden/InternalErrorShader");
        }
    }
}
