using UnityEngine;

namespace TestGame.Core
{
    /// <summary>An object the player can focus and use with the Interact action.</summary>
    public interface IInteractable
    {
        /// <summary>HUD prompt shown while the object is focused. Empty text hides the prompt.</summary>
        string InteractionPrompt { get; }

        /// <summary>
        /// Whether the interactor can use the object right now (for example, has the required key).
        /// A false value blocks the hold-to-interact while the prompt may still be shown.
        /// </summary>
        bool CanInteract(GameObject interactor);

        /// <summary>Performs the interaction. Called by gameplay only when <see cref="CanInteract"/> is true.</summary>
        void Interact(GameObject interactor);
    }
}
