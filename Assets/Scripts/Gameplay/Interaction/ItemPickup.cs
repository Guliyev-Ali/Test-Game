using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    public sealed class ItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _itemId;
        [SerializeField] private string _displayName;

        public string InteractionPrompt { get; private set; }

        private void Awake() => InteractionPrompt = "Hold to pick up " + _displayName;

        public bool CanInteract(GameObject interactor) =>
            isActiveAndEnabled && !string.IsNullOrWhiteSpace(_itemId)
            && interactor.TryGetComponent<CollectedItems>(out _);

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            interactor.GetComponent<CollectedItems>().Add(_itemId);
            gameObject.SetActive(false);
        }
    }
}
