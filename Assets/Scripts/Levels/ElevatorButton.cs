using TestGame.Core;
using UnityEngine;

namespace TestGame.Levels
{
    /// <summary>An elevator button: a floor button inside the car or a call button on a floor.</summary>
    public sealed class ElevatorButton : MonoBehaviour, IInteractable
    {
        public enum ButtonKind
        {
            Floor,
            Call,
        }

        [SerializeField] private Elevator _elevator;
        [SerializeField] private ButtonKind _kind = ButtonKind.Floor;
        [SerializeField] private int _floor;

        public string InteractionPrompt
        {
            get
            {
                if (_elevator == null || _elevator.IsMoving) return string.Empty;
                if (_kind == ButtonKind.Call)
                {
                    if (_elevator.CurrentFloor == _floor)
                        return _elevator.IsOpen ? string.Empty : "Press E to open elevator";
                    return "Press E to call elevator";
                }

                if (_elevator.CurrentFloor == _floor)
                    return _elevator.IsOpen ? "Press E to close doors" : "Press E to open doors";
                return "Press E: Floor " + (_floor + 1);
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            if (_elevator == null || _elevator.IsMoving) return false;
            if (_kind == ButtonKind.Call && _elevator.CurrentFloor == _floor && _elevator.IsOpen) return false;
            return true;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            _elevator.RequestFloor(_floor, _kind == ButtonKind.Call);
        }
    }
}
