using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    public sealed class ItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _itemId;
        [SerializeField] private string _displayName;

        public string InteractionPrompt { get; private set; }

        private Renderer[] _renderers;
        private MaterialPropertyBlock _highlight;

        private void Awake()
        {
            InteractionPrompt = "Press E to pick up " + _displayName;
            _renderers = GetComponentsInChildren<MeshRenderer>();
            _highlight = new MaterialPropertyBlock();
            _highlight.SetColor("_BaseColor", new Color(1f, 0.9f, 0.36f));
        }

        internal void SetHighlighted(bool highlighted)
        {
            foreach (Renderer part in _renderers)
            {
                if (part != null) part.SetPropertyBlock(highlighted ? _highlight : null);
            }
        }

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
