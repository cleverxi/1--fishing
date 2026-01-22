using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class GroundFollower : MonoBehaviour
    {
        [SerializeField] private float heightOffset = 0f;
        [SerializeField] private float probeUp = 120f;
        [SerializeField] private float probeDown = 200f;
        [SerializeField] private float followSharpness = 28f;

        private readonly List<Renderer> candidates = new List<Renderer>(512);
        private bool ready;

        private void Start()
        {
            RebuildCandidates();
        }

        public void RebuildCandidates()
        {
            candidates.Clear();
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            for (var i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var n = r.gameObject.name;
                if (string.IsNullOrWhiteSpace(n)) continue;
                var ln = n.ToLowerInvariant();

                if (ln.Contains("water")) continue;
                if (!IsLikelyWalkable(ln)) continue;
                candidates.Add(r);
            }

            if (candidates.Count == 0)
            {
                for (var i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null) continue;
                    var n = r.gameObject.name;
                    if (string.IsNullOrWhiteSpace(n)) continue;
                    if (n.ToLowerInvariant().Contains("water")) continue;
                    candidates.Add(r);
                }
            }

            ready = true;
        }

        private static bool IsLikelyWalkable(string ln)
        {
            if (ln.Contains("tile")) return true;
            if (ln.Contains("stairs")) return true;
            if (ln.Contains("bridge")) return true;
            if (ln.Contains("ground")) return true;
            if (ln.Contains("path")) return true;
            return false;
        }

        private void LateUpdate()
        {
            if (!ready) return;

            var p = transform.position;
            if (!TryGetGroundY(p, out var y)) return;

            var desiredY = y + heightOffset;
            p.y = Mathf.Lerp(p.y, desiredY, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            transform.position = p;
        }

        public bool TryGetGroundY(Vector3 position, out float groundY)
        {
            var best = float.NegativeInfinity;
            var found = false;

            var upLimit = position.y + probeUp;
            var downLimit = position.y - probeDown;

            for (var i = 0; i < candidates.Count; i++)
            {
                var r = candidates[i];
                if (r == null) continue;
                var b = r.bounds;

                if (position.x < b.min.x || position.x > b.max.x) continue;
                if (position.z < b.min.z || position.z > b.max.z) continue;

                var top = b.max.y;
                if (top > upLimit) continue;
                if (top < downLimit) continue;

                if (!found || top > best)
                {
                    found = true;
                    best = top;
                }
            }

            groundY = found ? best : 0f;
            return found;
        }
    }
}
