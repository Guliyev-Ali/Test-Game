using System.Collections.Generic;
using TestGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Marks an <see cref="ItemPickup"/> the player threw out of the inventory. Creates it, finds a free spot on
    /// the floor in front of the player and keeps it on whatever it lies on, so it rides along in the elevator.
    /// Picking it up destroys it. <see cref="Checkpoint"/> saves these separately from the level's own pickups.
    /// </summary>
    internal sealed class DroppedItem : MonoBehaviour
    {
        private const float Reach = 0.9f;
        private const float MinReach = 0.6f; // Closer than this it would lie inside the player's capsule.
        private const float HandHeight = 1f;
        private const float MaxDepth = 1f; // How far below the player's feet it may fall.
        private const float FallbackDepth = 10f;
        private const float SupportGap = 0.1f;

        // Straight ahead first, then further and further to the sides.
        private static readonly float[] Angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 180f };

        private Transform _ground;
        private Vector3 _pointOnGround;

        /// <summary>Puts an item on the floor near the player. False when nothing shows how the item looks.</summary>
        public static bool TryDrop(Transform player, InventorySlot item, int maxStack, IReadOnlyList<ItemPickup> looks)
        {
            DroppedItem dropped = Create(player, item, maxStack, looks);
            if (dropped == null)
                return false;

            dropped.PlaceNear(player);
            return true;
        }

        /// <summary>Puts a saved item back after the level was loaded and the player restored.</summary>
        public static void Restore(Transform player, CheckpointData.Dropped saved, IReadOnlyList<ItemPickup> looks)
        {
            DroppedItem dropped = Create(player, saved.Item, saved.MaxStack, looks);
            if (dropped == null)
                return;

            dropped.transform.SetPositionAndRotation(saved.Position, saved.Rotation);
            Physics.SyncTransforms();

            // The elevator may be on another floor now: then there is nothing under the item.
            Bounds bounds = dropped.GetBounds();
            var from = new Vector3(bounds.center.x, bounds.min.y + SupportGap, bounds.center.z);
            if (FindGround(from, 2f * SupportGap, player, out RaycastHit ground))
                dropped.RestOn(ground.transform);
            else
                dropped.PlaceNear(player);
        }

        // Follows moving ground. After Update, where the elevator moves.
        private void LateUpdate()
        {
            if (_ground == null)
                return;

            Vector3 position = _ground.TransformPoint(_pointOnGround);
            if ((position - transform.position).sqrMagnitude > 1e-8f)
                transform.position = position;
        }

        private static DroppedItem Create(Transform player, InventorySlot item, int maxStack,
            IReadOnlyList<ItemPickup> looks)
        {
            ItemPickup look = FindLook(player.gameObject.scene, item.ItemId, looks);
            if (look == null)
            {
                Debug.LogWarning("No pickup shows how a dropped \"" + item.ItemId + "\" looks.");
                return null;
            }

            ItemPickup pickup = Instantiate(look, look.transform.position, look.transform.rotation);
            pickup.name = "Dropped_" + item.ItemId;
            pickup.transform.localScale = look.transform.lossyScale;
            SceneManager.MoveGameObjectToScene(pickup.gameObject, player.gameObject.scene);

            var dropped = pickup.gameObject.AddComponent<DroppedItem>();
            pickup.SetContent(item, maxStack);
            pickup.gameObject.SetActive(true);
            Physics.SyncTransforms();
            return dropped;
        }

        // A picked-up item stays in the level turned off, so the thrown one looks exactly like it.
        private static ItemPickup FindLook(Scene scene, string itemId, IReadOnlyList<ItemPickup> looks)
        {
            foreach (ItemPickup pickup in Checkpoint.FindInScene<ItemPickup>(scene))
            {
                if (pickup.ItemId == itemId && !pickup.TryGetComponent(out DroppedItem _))
                    return pickup;
            }

            for (int i = 0; looks != null && i < looks.Count; i++)
            {
                if (looks[i] != null && looks[i].ItemId == itemId)
                    return looks[i];
            }

            return null;
        }

        private void PlaceNear(Transform player)
        {
            Bounds bounds = GetBounds();
            float radius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z), 0.1f, 0.3f);
            Vector3 hand = player.position + Vector3.up * HandHeight;
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;

            foreach (float angle in Angles)
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
                float reach = FreeDistance(hand, direction, radius, player);
                if (reach < MinReach)
                    continue;

                if (!FindGround(hand + direction * reach, HandHeight + MaxDepth, player, out RaycastHit spot) ||
                    IsTaken(spot.point, radius))
                    continue;

                PutOn(spot.point, spot.transform, bounds);
                return;
            }

            // Boxed in on every side: at the player's feet.
            if (FindGround(hand, HandHeight + FallbackDepth, player, out RaycastHit under))
                PutOn(under.point, under.transform, bounds);
            else
                PutOn(player.position, null, bounds);
        }

        private void PutOn(Vector3 point, Transform ground, Bounds bounds)
        {
            var bottom = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            transform.position += point - bottom;
            Physics.SyncTransforms();
            RestOn(ground);
        }

        private void RestOn(Transform ground)
        {
            _ground = ground;
            if (ground != null)
                _pointOnGround = ground.InverseTransformPoint(transform.position);
        }

        private Bounds GetBounds()
        {
            Collider[] parts = GetComponentsInChildren<Collider>();
            if (parts.Length == 0)
                return new Bounds(transform.position, Vector3.zero);

            Bounds bounds = parts[0].bounds;
            for (int i = 1; i < parts.Length; i++)
                bounds.Encapsulate(parts[i].bounds);

            return bounds;
        }

        // How far the item can go before a wall, a closed door or furniture. Never through them.
        private static float FreeDistance(Vector3 from, Vector3 direction, float radius, Transform player)
        {
            float free = Reach;
            foreach (RaycastHit hit in Physics.SphereCastAll(from, radius, direction, Reach,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance < free && !hit.collider.transform.IsChildOf(player) && !IsPickup(hit.collider))
                    free = hit.distance;
            }

            return free;
        }

        // The nearest surface below. Other pickups and bodies are no ground: they go away.
        private static bool FindGround(Vector3 from, float depth, Transform player, out RaycastHit ground)
        {
            ground = default;
            float distance = float.PositiveInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, depth,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= distance || hit.collider.transform.IsChildOf(player) || IsPickup(hit.collider)
                    || hit.collider.GetComponentInParent<IDamageable>() != null)
                    continue;

                ground = hit;
                distance = hit.distance;
            }

            return ground.collider != null;
        }

        private bool IsTaken(Vector3 point, float radius)
        {
            foreach (Collider other in Physics.OverlapSphere(point, radius, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                if (IsPickup(other) && !other.transform.IsChildOf(transform))
                    return true;
            }

            return false;
        }

        private static bool IsPickup(Collider part) => part.GetComponentInParent<ItemPickup>() != null;
    }
}
