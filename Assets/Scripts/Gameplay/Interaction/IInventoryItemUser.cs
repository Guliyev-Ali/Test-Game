using TestGame.Core;

namespace TestGame.Gameplay
{
    /// <summary>
    /// A component on the player that knows what to do with some inventory items. The <see cref="Inventory"/>
    /// asks every user on its object in turn until one of them uses the item.
    /// </summary>
    public interface IInventoryItemUser
    {
        ItemUseResult TryUse(InventorySlot item);
    }
}
