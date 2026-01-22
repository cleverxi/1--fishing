using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 10f, -10f);
        [SerializeField] private float followSharpness = 12f;
        [SerializeField] private float yaw = 45f;
        [SerializeField] private float pitch = 50f;

        private void LateUpdate()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var desiredPos = target.position + rot * offset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            transform.rotation = Quaternion.Lerp(transform.rotation, rot, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SnapNow()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = target.position + rot * offset;
            transform.rotation = rot;
        }
    }
}

