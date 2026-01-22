using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class CameraStartupFocus : MonoBehaviour
    {
        [SerializeField] private float forceSeconds = 1.2f;

        private float t;
        private FollowCamera follow;
        private TopDownPlayerController player;

        private void Awake()
        {
            follow = GetComponent<FollowCamera>();
        }

        private void Start()
        {
            if (player == null && CyberFishing.Core.RuntimeAutoBootstrap.TryGetSpawnedPlayer(out var p)) player = p;
            if (player == null) player = FindObjectOfType<TopDownPlayerController>(false);
            if (follow == null) follow = GetComponent<FollowCamera>();
            if (follow != null && player != null) follow.SetTarget(player.transform);
            if (follow != null) follow.SnapNow();
        }

        private void LateUpdate()
        {
            if (t > forceSeconds) { enabled = false; return; }
            t += Time.deltaTime;

            if (player == null && CyberFishing.Core.RuntimeAutoBootstrap.TryGetSpawnedPlayer(out var p)) player = p;
            if (player == null) player = FindObjectOfType<TopDownPlayerController>(false);
            if (follow == null) follow = GetComponent<FollowCamera>();

            if (follow != null) follow.enabled = true;
            if (follow != null && player != null) follow.SetTarget(player.transform);
        }
    }
}
