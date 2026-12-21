using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    public sealed class InteractableDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform _hinge;
        [SerializeField] private BoxCollider _panel;
        [Tooltip("Leave empty for an unlocked door.")]
        [SerializeField] private string _requiredKeyId;
        [SerializeField, Min(1f)] private float _degreesPerSecond = 150f;

        private Quaternion _closed;
        private Quaternion _goal;
        private bool _locked;
        private bool _open;
        private CharacterController _user;

        private bool _moving;

        public string InteractionPrompt => _moving ? string.Empty
            : _locked ? "Press E to unlock with key"
            : _open ? "Press E to close" : "Press E to open";

        private void Awake()
        {
            _closed = _goal = _hinge.localRotation;
            _locked = !string.IsNullOrWhiteSpace(_requiredKeyId);
        }

        public bool CanInteract(GameObject interactor) =>
            isActiveAndEnabled && !_moving && (!_locked ||
                (interactor.TryGetComponent(out CollectedItems items) && items.CountOf(_requiredKeyId) > 0));

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            _locked = false;
            _open = !_open;
            _moving = true;
            _user = interactor.GetComponent<CharacterController>();
            // The panel extends along local +X. Swing away from the player.
            float side = transform.InverseTransformPoint(interactor.transform.position).z;
            _goal = _open ? _closed * Quaternion.Euler(0f, side > 0f ? 90f : -90f, 0f) : _closed;
        }

        private void Update()
        {
            if (!_moving) return;

            Quaternion next = Quaternion.RotateTowards(_hinge.localRotation, _goal,
                _degreesPerSecond * Time.deltaTime);
            // The collider is on the hinge. Wait if the player obstructs the swing.
            if (_user != null && Physics.ComputePenetration(
                    _panel, _hinge.position, transform.rotation * next,
                    _user, _user.transform.position, _user.transform.rotation, out _, out _))
            {
                return;
            }

            _moving = next != _goal;
            _hinge.localRotation = _moving ? next : _goal;
        }
    }
}
