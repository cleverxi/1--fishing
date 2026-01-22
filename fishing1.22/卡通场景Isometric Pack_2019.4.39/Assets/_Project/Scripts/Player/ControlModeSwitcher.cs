using System.Collections.Generic;
using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class ControlModeSwitcher : MonoBehaviour
    {
        private enum Mode
        {
            Character = 0,
            FreeCamera = 1
        }

        [SerializeField] private KeyCode toggleKey = KeyCode.Tab;
        [SerializeField] private KeyCode focusKey = KeyCode.F2;
        [SerializeField] private float freeMoveSpeed = 5.2f;
        [SerializeField] private float freeLookSensitivity = 2.5f;
        [SerializeField] private KeyCode lookKey = KeyCode.Mouse1;
        [SerializeField] private float orbitDistance = 18f;
        [SerializeField] private Vector2 orbitPitchClamp = new Vector2(20f, 80f);
        [SerializeField] private Vector2 orbitDistanceClamp = new Vector2(8f, 40f);
        [SerializeField] private float orbitZoomSpeed = 12f;

        private Mode mode = Mode.Character;

        private TopDownPlayerController player;
        private FollowCamera follow;
        private Camera cam;
        private float yaw;
        private float pitch;
        private readonly List<Behaviour> suppressed = new List<Behaviour>(8);

        public void Initialize(TopDownPlayerController playerController, FollowCamera followCamera)
        {
            player = playerController;
            follow = followCamera;
            cam = GetComponent<Camera>();
            if (player != null) freeMoveSpeed = player.MoveSpeed;
            ApplyMode(mode);
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            if (player == null)
            {
                if (CyberFishing.Core.RuntimeAutoBootstrap.TryGetSpawnedPlayer(out var p)) player = p;
                if (player == null) player = FindObjectOfType<TopDownPlayerController>(false);
            }
            if (follow == null) follow = GetComponent<FollowCamera>();
            if (cam != null)
            {
                var e = cam.transform.rotation.eulerAngles;
                yaw = e.y;
                pitch = e.x;
            }
            mode = Mode.Character;
            ApplyMode(mode);
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                mode = mode == Mode.Character ? Mode.FreeCamera : Mode.Character;
                ApplyMode(mode);
            }

            if (Input.GetKeyDown(focusKey))
            {
                mode = Mode.Character;
                ApplyMode(mode);
            }

            if (mode == Mode.FreeCamera) UpdateFreeCamera();
        }

        private void ApplyMode(Mode m)
        {
            if (follow != null) follow.enabled = m == Mode.Character;
            if (player != null) player.enabled = m == Mode.Character;

            if (m == Mode.Character)
            {
                if (follow != null && player != null) follow.SetTarget(player.transform);
                if (follow != null) follow.SnapNow();
                SuppressOtherCameraBehaviours();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                RestoreSuppressedBehaviours();
                if (player != null)
                {
                    var toCam = transform.position - player.transform.position;
                    var d = toCam.magnitude;
                    if (d > 0.01f) orbitDistance = d;
                    var e = transform.rotation.eulerAngles;
                    yaw = e.y;
                    pitch = e.x;
                }
            }
        }

        private void SuppressOtherCameraBehaviours()
        {
            suppressed.Clear();
            var behaviours = GetComponents<Behaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var b = behaviours[i];
                if (b == null) continue;
                if (!b.enabled) continue;
                if (b == this) continue;
                if (follow != null && b == follow) continue;
                if (cam != null && b == cam) continue;
                var typeName = b.GetType().Name;
                if (typeName == "AudioListener") continue;
                b.enabled = false;
                suppressed.Add(b);
            }
        }

        private void RestoreSuppressedBehaviours()
        {
            for (var i = 0; i < suppressed.Count; i++)
            {
                var b = suppressed[i];
                if (b == null) continue;
                b.enabled = true;
            }
            suppressed.Clear();
        }

        private void UpdateFreeCamera()
        {
            if (player == null)
            {
                if (CyberFishing.Core.RuntimeAutoBootstrap.TryGetSpawnedPlayer(out var p)) player = p;
                if (player == null) player = FindObjectOfType<TopDownPlayerController>(false);
            }
            if (player == null) return;

            var look = Input.GetKey(lookKey);
            if (look)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                yaw += Input.GetAxis("Mouse X") * freeLookSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * freeLookSensitivity;
                pitch = Mathf.Clamp(pitch, orbitPitchClamp.x, orbitPitchClamp.y);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            var scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                orbitDistance = Mathf.Clamp(orbitDistance - scroll * orbitZoomSpeed, orbitDistanceClamp.x, orbitDistanceClamp.y);
            }

            var pivot = player.transform.position;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = pivot - (rot * Vector3.forward) * orbitDistance;
            transform.rotation = rot;
        }
    }
}

