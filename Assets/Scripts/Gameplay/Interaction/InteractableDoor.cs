using System;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    public sealed class InteractableDoor : MonoBehaviour, IInteractable, IInteractorPrompt
    {
        private const string LockedPrompt = "Locked";
        private const string UnlockPrompt = "Press E to unlock";
        private const float OpenAngle = 90f;

        [SerializeField] private Transform _hinge;
        [SerializeField] private BoxCollider _panel;
        [Tooltip("Leave empty for an unlocked door.")]
        [SerializeField] private string _requiredKeyId;
        [Tooltip("Take the key out of the inventory when the door is unlocked.")]
        [SerializeField] private bool _consumeKey = true;
        [SerializeField, Min(1f)] private float _degreesPerSecond = 150f;

        private Quaternion _closed;
        private Quaternion _goal;
        private bool _locked;
        private bool _open;
        private float _swing = OpenAngle;
        private CharacterController _user;

        private bool _moving;

        /// <summary>Raised when the door starts to open or close; <see cref="IsOpen"/> says which.</summary>
        public event Action<InteractableDoor> MoveStarted;

        /// <summary>Raised when the door has finished opening or closing.</summary>
        public event Action<InteractableDoor> MoveFinished;

        // Without a known interactor a locked door can only say that it is locked.
        public string InteractionPrompt => _moving ? string.Empty
            : _locked ? LockedPrompt
            : _open ? "Press E to close" : "Press E to open";

        string IInteractorPrompt.GetPromptFor(GameObject interactor) =>
            !_moving && _locked && HasKey(interactor) ? UnlockPrompt : InteractionPrompt;

        private void Awake()
        {
            _closed = _goal = _hinge.localRotation;
            _locked = !string.IsNullOrWhiteSpace(_requiredKeyId);
        }

        internal bool IsLocked => _locked;
        public bool IsOpen => _open;

        /// <summary>Angle of the last opening: plus or minus 90 degrees, away from whoever opened it.</summary>
        internal float Swing => _swing;

        /// <summary>Puts the door into a saved state at once, for loading a checkpoint.</summary>
        internal void Restore(bool locked, bool open, float swing)
        {
            _locked = locked;
            _open = open && !locked;
            _moving = false;
            _swing = swing;
            _goal = _open ? OpenRotation : _closed;
            _hinge.localRotation = _goal;
        }

        private Quaternion OpenRotation => _closed * Quaternion.Euler(0f, _swing, 0f);

        public bool CanInteract(GameObject interactor) =>
            isActiveAndEnabled && !_moving && (!_locked || HasKey(interactor));

        private bool HasKey(GameObject interactor) =>
            interactor != null && interactor.TryGetComponent(out Inventory items)
            && items.CountOf(_requiredKeyId) > 0;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;

            if (_locked && _consumeKey)
                interactor.GetComponent<Inventory>().TryRemove(_requiredKeyId);

            _locked = false;
            _open = !_open;
            _moving = true;
            _user = interactor.GetComponent<CharacterController>();
            // The panel extends along local +X. Swing away from the player.
            float side = transform.InverseTransformPoint(interactor.transform.position).z;
            if (_open)
                _swing = side > 0f ? OpenAngle : -OpenAngle;
            _goal = _open ? OpenRotation : _closed;
            MoveStarted?.Invoke(this);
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
            if (!_moving)
                MoveFinished?.Invoke(this);
        }
    }
}
