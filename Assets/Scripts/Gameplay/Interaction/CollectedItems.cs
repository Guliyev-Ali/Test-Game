using System;
using System.Collections.Generic;
using UnityEngine;

namespace TestGame.Gameplay
{
    // Player-local pickup counts until the slot inventory is introduced.
    public sealed class CollectedItems : MonoBehaviour
    {
        private readonly Dictionary<string, int> _counts = new();

        /// <summary>Raised with the item id after an item was added or removed.</summary>
        public event Action<string> Changed;

        public int CountOf(string itemId) =>
            !string.IsNullOrEmpty(itemId) && _counts.TryGetValue(itemId, out int count) ? count : 0;

        public void Add(string itemId)
        {
            _counts[itemId] = CountOf(itemId) + 1;
            Changed?.Invoke(itemId);
        }

        /// <summary>Takes one item away. Returns false when there is none.</summary>
        public bool TryRemove(string itemId)
        {
            int count = CountOf(itemId);
            if (count == 0) return false;

            _counts[itemId] = count - 1;
            Changed?.Invoke(itemId);
            return true;
        }
    }
}
