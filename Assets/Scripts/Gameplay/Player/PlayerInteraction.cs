using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Transform _view;
        [SerializeField, Min(0.1f)] private float _reach = 2.5f;

        private PlayerInputReader _input;
        private IInteractable _heldTarget;
        private string _prompt = string.Empty;

        private void Awake() => _input = GetComponent<PlayerInputReader>();

        private void LateUpdate()
        {
            if (Time.timeScale == 0f || Cursor.lockState != CursorLockMode.Locked)
            {
                ClearFocus();
                return;
            }

            IInteractable target = GetTarget();
            bool available = target != null && target.CanInteract(gameObject);
            if (!available || !_input.IsInteractHeld || target != _heldTarget)
            {
                _heldTarget = null;
            }

            // Bind the entire Input System hold to the object under the initial press.
            if (available && _input.WasInteractPressed)
            {
                _heldTarget = target;
            }

            if (_heldTarget != null && _input.WasInteractPerformed)
            {
                _heldTarget = null;
                target.Interact(gameObject);
                target = GetTarget();
            }

            SetPrompt(target?.InteractionPrompt);
        }

        private IInteractable GetTarget()
        {
            if (!Physics.Raycast(_view.position, _view.forward, out RaycastHit hit, _reach,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            var target = hit.collider.GetComponentInParent<IInteractable>();
            return target is Behaviour behaviour && !behaviour.isActiveAndEnabled ? null : target;
        }

        private void SetPrompt(string text)
        {
            text ??= string.Empty;
            if (text == _prompt) return;

            _prompt = text;
            GameEvents.RaiseInteractionPromptChanged(new InteractionPromptChangedEvent(text));
        }

        private void ClearFocus()
        {
            _heldTarget = null;
            SetPrompt(string.Empty);
        }

        private void OnDisable() => ClearFocus();
    }
}
