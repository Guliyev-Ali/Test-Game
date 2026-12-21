using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Uses medicine and batteries from the inventory: painkillers and bandages heal through <see cref="Health"/>,
    /// a battery goes into the <see cref="Flashlight"/>. Nothing is used when it would be wasted.
    /// </summary>
    public sealed class PlayerItemUse : MonoBehaviour, IInventoryItemUser
    {
        [SerializeField] private Health _health;
        [SerializeField] private Flashlight _flashlight;

        [Header("Item ids")]
        [SerializeField] private string _painkillersId = "painkillers";
        [SerializeField] private string _bandageId = "bandage";

        public ItemUseResult TryUse(InventorySlot item)
        {
            if (item.IsEmpty)
                return ItemUseResult.NotUsed;

            if (_health != null && item.ItemId == _painkillersId)
                return _health.UseMedicine(MedicineType.Painkillers) ? ItemUseResult.Consumed : ItemUseResult.NotUsed;

            if (_health != null && item.ItemId == _bandageId)
                return _health.UseMedicine(MedicineType.Bandage) ? ItemUseResult.Consumed : ItemUseResult.NotUsed;

            if (_flashlight != null && item.ItemId == _flashlight.BatteryItemId)
                return _flashlight.InsertBattery() ? ItemUseResult.Consumed : ItemUseResult.NotUsed;

            return ItemUseResult.NotUsed;
        }
    }
}
