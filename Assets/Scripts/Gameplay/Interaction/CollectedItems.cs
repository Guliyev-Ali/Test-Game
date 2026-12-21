using System.Collections.Generic;
using UnityEngine;

namespace TestGame.Gameplay
{
    // Player-local pickup counts until the slot inventory is introduced.
    public sealed class CollectedItems : MonoBehaviour
    {
        private readonly Dictionary<string, int> _counts = new();

        public int CountOf(string itemId) =>
            !string.IsNullOrEmpty(itemId) && _counts.TryGetValue(itemId, out int count) ? count : 0;

        public void Add(string itemId) => _counts[itemId] = CountOf(itemId) + 1;

        /// <summary>Takes one item away. Returns false when there is none.</summary>
        public bool TryRemove(string itemId)
        {
            int count = CountOf(itemId);
            if (count == 0) return false;

            _counts[itemId] = count - 1;
            return true;
        }
    }
}
