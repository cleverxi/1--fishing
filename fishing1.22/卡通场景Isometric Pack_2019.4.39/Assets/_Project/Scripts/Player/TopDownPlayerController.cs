using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class TopDownPlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 5.2f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private bool isometricInput = true;
        [SerializeField] private bool lockToGroundPlane = false;
        [SerializeField] private float groundY = 0f;

        public float MoveSpeed => moveSpeed;

        private GroundFollower groundFollower;

        private void Awake()
        {
            groundFollower = GetComponent<GroundFollower>();
        }

        private void Update()
        {
            var input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            var move = new Vector3(input.x, 0f, input.y);

            if (isometricInput)
            {
                var rot = Quaternion.Euler(0f, 45f, 0f);
                move = rot * move;
            }

            move = Vector3.ClampMagnitude(move, 1f);
            var desired = move * moveSpeed;
            var delta = desired * Time.deltaTime;
            var start = transform.position;
            var candidate = start + delta;

            if (groundFollower != null && delta.sqrMagnitude > 0.0001f)
            {
                var probe = candidate;
                probe.y = start.y + 50f;
                if (!groundFollower.TryGetGroundY(probe, out _))
                {
                    candidate = start;
                    delta = Vector3.zero;
                }
            }

            transform.position = candidate;
            if (lockToGroundPlane)
            {
                var p = transform.position;
                p.y = groundY;
                transform.position = p;
            }

            var planar = new Vector3(delta.x, 0f, delta.z);
            if (planar.sqrMagnitude > 0.01f)
            {
                var targetRot = Quaternion.LookRotation(planar.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
            }
        }
    }
}

