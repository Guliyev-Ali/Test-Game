using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Transform _view;
        [SerializeField, Min(0.1f)] private float _reach = 2.5f;
        [SerializeField, Min(0f)] private float _pickupTolerance = 0.18f;

        private readonly RaycastHit[] _nearby = new RaycastHit[16];
        private readonly RaycastHit[] _sightHits = new RaycastHit[16];
        private PlayerInputReader _input;
        private ItemPickup _highlighted;
        private string _prompt = string.Empty;

        private void Awake() => _input = GetComponent<PlayerInputReader>();

        private void LateUpdate()
        {
            if (Time.timeScale == 0f || Cursor.lockState != CursorLockMode.Locked)
            {
                SetFocus(null);
                return;
            }

            IInteractable target = GetTarget();
            // Use the press edge, independent of the shared action's Hold duration.
            if (_input.WasInteractPressed && target != null && target.CanInteract(gameObject))
            {
                target.Interact(gameObject);
                target = GetTarget();
            }

            SetFocus(target);
        }

        private IInteractable GetTarget()
        {
            var ray = new Ray(_view.position, _view.forward);
            IInteractable direct = null;
            float distance = _reach;
            if (FirstVisibleHit(ray, out RaycastHit hit))
            {
                distance = hit.distance;
                direct = hit.collider.GetComponentInParent<IInteractable>();
                if (direct is Behaviour behaviour && !behaviour.isActiveAndEnabled) direct = null;
                if (direct is ItemPickup) return direct;
            }

            if (_pickupTolerance <= 0f) return direct;

            // A visible pickup in front of a distant door takes priority over the door.
            int count = Physics.SphereCastNonAlloc(ray, _pickupTolerance, _nearby, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestAlignment = 0f;
            ItemPickup best = null;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = _nearby[i].collider;
                var pickup = candidate.GetComponentInParent<ItemPickup>();
                if (pickup == null || !pickup.CanInteract(gameObject)) continue;

                Vector3 direction = candidate.bounds.center - ray.origin;
                float alignment = Vector3.Dot(ray.direction, direction.normalized);
                if (alignment <= bestAlignment ||
                    !FirstVisibleHit(new Ray(ray.origin, direction), out RaycastHit visible) ||
                    visible.collider.GetComponentInParent<ItemPickup>() != pickup) continue;

                bestAlignment = alignment;
                best = pickup;
            }

            return best != null ? best : direct;
        }

        // Looking down can intersect the top of the player's own capsule.
        private bool FirstVisibleHit(Ray ray, out RaycastHit nearest)
        {
            nearest = default;
            RaycastHit[] hits = _sightHits;
            int count = Physics.RaycastNonAlloc(ray, hits, _reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // A full buffer may have dropped the nearest hit (results are unordered).
            // Rare in practice, so the allocating query is acceptable here.
            if (count == hits.Length)
            {
                hits = Physics.RaycastAll(ray, _reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= distance || hit.collider.transform.IsChildOf(transform)) continue;

                nearest = hit;
                distance = hit.distance;
            }

            return nearest.collider != null;
        }

        private void SetFocus(IInteractable target)
        {
            var pickup = target as ItemPickup;
            if (pickup != _highlighted)
            {
                if (_highlighted != null) _highlighted.SetHighlighted(false);
                _highlighted = pickup;
                if (_highlighted != null) _highlighted.SetHighlighted(true);
            }

            string text = target is IInteractorPrompt contextual ? contextual.GetPromptFor(gameObject)
                : target?.InteractionPrompt ?? string.Empty;
            if (text == _prompt) return;

            _prompt = text;
            GameEvents.RaiseInteractionPromptChanged(new InteractionPromptChangedEvent(text));
        }

        private void OnDisable() => SetFocus(null);
    }
}
