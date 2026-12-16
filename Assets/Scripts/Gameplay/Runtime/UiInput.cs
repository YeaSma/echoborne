using UnityEngine.InputSystem;

namespace Echoborne.Gameplay
{
    // Oyun durmuşken açılan ekranların girişi. Oyuncunun girişinden ayrı okunur: o, donmuşken susar.
    public static class UiInput
    {
        public static bool Next
        {
            get
            {
                Keyboard k = Keyboard.current;
                return (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                    || (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame))
                    || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            }
        }

        public static bool NextHeld
        {
            get
            {
                return (Mouse.current != null && Mouse.current.leftButton.isPressed)
                    || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
                    || (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
            }
        }

        public static bool Skip
        {
            get
            {
                return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
            }
        }
    }
}
