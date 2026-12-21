using UnityEngine;

namespace TestGame.Gameplay
{
    // Looking down can intersect the top of the player's own capsule.
    internal sealed class PlayerRaycast
    {
        private readonly RaycastHit[] _buffer = new RaycastHit[16];

        public bool TryHit(Ray ray, Transform owner, float range, int layers, out RaycastHit nearest)
        {
            nearest = default;
            RaycastHit[] hits = _buffer;
            int count = Physics.RaycastNonAlloc(ray, hits, range, layers, QueryTriggerInteraction.Ignore);
            // A full buffer may have dropped the nearest hit (results are unordered).
            if (count == hits.Length)
            {
                hits = Physics.RaycastAll(ray, range, layers, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= distance || (owner != null && hit.collider.transform.IsChildOf(owner)))
                    continue;

                nearest = hit;
                distance = hit.distance;
            }

            return nearest.collider != null;
        }
    }
}
