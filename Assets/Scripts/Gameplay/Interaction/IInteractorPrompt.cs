using UnityEngine;

namespace TestGame.Gameplay
{
    // Optional for interactables whose prompt depends on who looks at them,
    // for example a locked door that needs a key the player may not have.
    internal interface IInteractorPrompt
    {
        string GetPromptFor(GameObject interactor);
    }
}
