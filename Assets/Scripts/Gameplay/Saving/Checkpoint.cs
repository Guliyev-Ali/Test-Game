using System;
using System.Collections.Generic;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestGame.Gameplay
{
    /// <summary>
    /// The last save made at a radio. When the same level is loaded again (after death), the player and the level
    /// are put back the way they were at the save: position, health, stamina, flashlight, inventory, guns, and the
    /// items picked up or dropped, doors unlocked, scares seen and enemies killed. Kept in memory for the play session;
    /// saving to disk comes later.
    /// </summary>
    [NoAutoStaticsCleanup] // ResetForPlayMode clears the save and the listeners when Play Mode starts.
    public static class Checkpoint
    {
        private const string PlayerTag = "Player";

        private static CheckpointData _data;

        /// <summary>Raised after a save, with the radio id.</summary>
        public static event Action<string> Saved;

        public static bool HasSave => _data != null;

        /// <summary>Radios the player has listened to, in any order. For the final scene later.</summary>
        public static int HeardRadioCount => _data != null ? _data.HeardRadios.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlayMode()
        {
            _data = null;
            Saved = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Forgets the save, for example when a new game starts.</summary>
        public static void Clear() => _data = null;

        /// <summary>Saves the current state of the player and the active level.</summary>
        public static void Save(GameObject player, string radioId)
        {
            if (player == null)
                return;

            var data = new CheckpointData
            {
                ScenePath = player.scene.path,
                RadioId = radioId,
                Position = player.transform.position,
                Yaw = player.transform.eulerAngles.y
            };

            if (_data != null)
                data.HeardRadios.UnionWith(_data.HeardRadios);
            if (!string.IsNullOrEmpty(radioId))
                data.HeardRadios.Add(radioId);

            CapturePlayer(player, data);
            CaptureLevel(player.scene, data);
            _data = data;
            Saved?.Invoke(radioId);
        }

        private static void CapturePlayer(GameObject player, CheckpointData data)
        {
            if (player.TryGetComponent(out PlayerLook look))
                data.Pitch = look.Pitch;
            if (player.TryGetComponent(out Health health))
                data.Health = health.Current;
            if (player.TryGetComponent(out Stamina stamina))
                data.Stamina = stamina.Current;
            if (player.TryGetComponent(out Flashlight flashlight))
            {
                data.FlashlightCharge = flashlight.Charge;
                data.FlashlightOn = flashlight.IsOn;
            }

            if (player.TryGetComponent(out Inventory inventory))
            {
                data.Slots = new Core.InventorySlot[Inventory.SlotCount];
                data.MaxStacks = new int[Inventory.SlotCount];
                for (int i = 0; i < Inventory.SlotCount; i++)
                {
                    data.Slots[i] = inventory.GetSlot(i);
                    data.MaxStacks[i] = inventory.MaxStackAt(i);
                }

                data.SelectedSlot = inventory.SelectedIndex;
            }

            foreach (Gun gun in player.GetComponentsInChildren<Gun>(true))
                data.Guns[PathOf(gun.transform)] = new Vector2Int(gun.InMagazine, gun.LooseReserve);

            if (player.TryGetComponent(out WeaponHolder holder))
                data.EquippedWeapon = holder.EquippedItemId;

        }

        private static void CaptureLevel(Scene scene, CheckpointData data)
        {
            foreach (ItemPickup pickup in FindInScene<ItemPickup>(scene))
            {
                if (pickup.TryGetComponent(out DroppedItem _))
                {
                    if (pickup.gameObject.activeSelf)
                        data.DroppedItems.Add(new CheckpointData.Dropped
                        {
                            Item = pickup.Content,
                            MaxStack = pickup.MaxStack,
                            Position = pickup.transform.position,
                            Rotation = pickup.transform.rotation
                        });
                }
                else if (!pickup.gameObject.activeSelf)
                    data.PickedUp.Add(PathOf(pickup.transform));
            }

            foreach (InteractableDoor door in FindInScene<InteractableDoor>(scene))
            {
                if (!door.IsLocked)
                    data.UnlockedDoors.Add(PathOf(door.transform));
                if (door.IsOpen)
                    data.OpenDoors[PathOf(door.transform)] = door.Swing;
            }

            foreach (ScareTrigger scare in FindInScene<ScareTrigger>(scene))
            {
                if (scare.HasFired)
                    data.FiredScares.Add(PathOf(scare.transform));
            }

            foreach (EnemyAI enemy in FindInScene<EnemyAI>(scene))
            {
                if (enemy.State == EnemyState.Dead || !enemy.gameObject.activeSelf)
                    data.DeadEnemies.Add(PathOf(enemy.transform));
            }

            foreach (BossEncounter encounter in FindInScene<BossEncounter>(scene))
            {
                if (encounter.IsDefeated)
                    data.WonEncounters.Add(PathOf(encounter.transform));
            }
        }

        // Runs after the new scene's Awake and OnEnable, before any Start.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_data == null || mode != LoadSceneMode.Single || scene.path != _data.ScenePath)
                return;

            foreach (ItemPickup pickup in FindInScene<ItemPickup>(scene))
            {
                if (_data.PickedUp.Contains(PathOf(pickup.transform)))
                    pickup.gameObject.SetActive(false);
            }

            foreach (InteractableDoor door in FindInScene<InteractableDoor>(scene))
            {
                string path = PathOf(door.transform);
                bool open = _data.OpenDoors.TryGetValue(path, out float swing);
                door.Restore(!_data.UnlockedDoors.Contains(path) && door.IsLocked, open, open ? swing : door.Swing);
            }

            foreach (ScareTrigger scare in FindInScene<ScareTrigger>(scene))
            {
                if (_data.FiredScares.Contains(PathOf(scare.transform)))
                    scare.MarkAsFired();
            }

            foreach (EnemyAI enemy in FindInScene<EnemyAI>(scene))
            {
                if (_data.DeadEnemies.Contains(PathOf(enemy.transform)))
                    enemy.gameObject.SetActive(false);
            }

            foreach (BossEncounter encounter in FindInScene<BossEncounter>(scene))
            {
                if (_data.WonEncounters.Contains(PathOf(encounter.transform)))
                    encounter.MarkAsDefeated();
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.CompareTag(PlayerTag))
                {
                    RestorePlayer(root);
                    RestoreDroppedItems(root);
                    break;
                }
            }
        }

        private static void RestorePlayer(GameObject player)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null)
                controller.enabled = false;
            player.transform.SetPositionAndRotation(_data.Position, Quaternion.Euler(0f, _data.Yaw, 0f));
            if (controller != null)
                controller.enabled = true;

            if (player.TryGetComponent(out PlayerLook look))
                look.Pitch = _data.Pitch;
            if (player.TryGetComponent(out Health health))
                health.RestoreCurrent(_data.Health);
            if (player.TryGetComponent(out Stamina stamina))
                stamina.SetCurrent(_data.Stamina);
            if (player.TryGetComponent(out Flashlight flashlight))
                flashlight.Restore(_data.FlashlightCharge, _data.FlashlightOn);
            if (_data.Slots != null && player.TryGetComponent(out Inventory inventory))
                inventory.Restore(_data.Slots, _data.MaxStacks, _data.SelectedSlot);

            foreach (Gun gun in player.GetComponentsInChildren<Gun>(true))
            {
                if (_data.Guns.TryGetValue(PathOf(gun.transform), out Vector2Int ammo))
                    gun.Restore(ammo.x, ammo.y);
            }

            if (player.TryGetComponent(out WeaponHolder holder))
                holder.EquipOnLoad(_data.EquippedWeapon);

        }

        // Last: new objects must not change the sibling indices the saved paths are built from.
        private static void RestoreDroppedItems(GameObject player)
        {
            IReadOnlyList<ItemPickup> looks =
                player.TryGetComponent(out Inventory inventory) ? inventory.DropLooks : null;
            foreach (CheckpointData.Dropped item in _data.DroppedItems)
                DroppedItem.Restore(player.transform, item, looks);
        }

        internal static T[] FindInScene<T>(Scene scene) where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
                found.AddRange(root.GetComponentsInChildren<T>(true));

            return found.ToArray();
        }

        // Hierarchy path with sibling indices: the same object gets the same key every time the level loads.
        private static string PathOf(Transform target)
        {
            var path = new StringBuilder();
            for (Transform t = target; t != null; t = t.parent)
                path.Insert(0, "/" + t.name + "#" + t.GetSiblingIndex());

            return path.ToString();
        }
    }
}
