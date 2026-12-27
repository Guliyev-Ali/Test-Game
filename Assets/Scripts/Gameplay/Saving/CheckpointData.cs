using System.Collections.Generic;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>Everything a checkpoint remembers: the player's state and what has changed in the level.</summary>
    internal sealed class CheckpointData
    {
        /// <summary>An item the player threw out of the inventory, lying in the level.</summary>
        public struct Dropped
        {
            public InventorySlot Item;
            public int MaxStack;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        public string ScenePath;
        public string RadioId;

        public Vector3 Position;
        public float Yaw;
        public float Pitch;

        public float Health;
        public float Stamina;
        public float FlashlightCharge;
        public bool FlashlightOn;

        public InventorySlot[] Slots;
        public int[] MaxStacks;
        public int SelectedSlot;

        /// <summary>Per gun (by its path under the player): rounds in the magazine and loose spare rounds.</summary>
        public readonly Dictionary<string, Vector2Int> Guns = new();
        public string EquippedWeapon;

        public readonly HashSet<string> PickedUp = new();
        public readonly List<Dropped> DroppedItems = new();
        public readonly HashSet<string> UnlockedDoors = new();

        /// <summary>Open doors and the angle each one was opened to.</summary>
        public readonly Dictionary<string, float> OpenDoors = new();
        public readonly HashSet<string> FiredScares = new();
        public readonly HashSet<string> DeadEnemies = new();

        /// <summary>Boss fights already won. A fight that was still going starts over.</summary>
        public readonly HashSet<string> WonEncounters = new();
        public readonly HashSet<string> HeardRadios = new();
    }
}
