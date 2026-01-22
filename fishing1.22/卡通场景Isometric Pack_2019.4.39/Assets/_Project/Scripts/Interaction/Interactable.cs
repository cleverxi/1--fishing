using UnityEngine;

namespace CyberFishing.Interaction
{
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] private string interactionName = "Interact";
        public string InteractionName => interactionName;

        public void SetInteractionName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            interactionName = name;
        }

        public virtual bool CanInteract(GameObject interactor) => true;
        public abstract void Interact(GameObject interactor);
    }
}

