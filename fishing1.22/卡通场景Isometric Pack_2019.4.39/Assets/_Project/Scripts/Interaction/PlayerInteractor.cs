using UnityEngine;

namespace CyberFishing.Interaction
{
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float radius = 6.0f;
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        public Interactable Current { get; private set; }

        private void Update()
        {
            FindBestInteractable();

            if (Current == null) return;
            if (!Input.GetKeyDown(interactKey)) return;
            if (!Current.CanInteract(gameObject)) return;
            Current.Interact(gameObject);
        }

        private void FindBestInteractable()
        {
            Interactable best = null;
            var bestDistanceSqr = float.PositiveInfinity;

            var all = FindObjectsOfType<Interactable>(false);
            for (var i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (!candidate.isActiveAndEnabled) continue;

                var delta = candidate.transform.position - transform.position;
                delta.y = 0f;
                var d = delta.sqrMagnitude;
                if (d > radius * radius) continue;
                if (!candidate.CanInteract(gameObject)) continue;
                if (d >= bestDistanceSqr) continue;
                bestDistanceSqr = d;
                best = candidate;
            }

            Current = best;
        }
    }
}

