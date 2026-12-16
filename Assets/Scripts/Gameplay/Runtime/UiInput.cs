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

        // ---------------- menüler ----------------

        // pause açar ve kapatır: Esc ya da gamepad Start
        public static bool Pause { get { return Skip; } }

        // menüde geri: Esc, Start ya da gamepad B
        public static bool Back { get { return Skip || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame); } }

        // odaktaki satırı seçer. Fare burada yok: fare yalnız düğmenin üstündeyse seçer (menü kendisi bakar)
        public static bool Confirm
        {
            get
            {
                Keyboard k = Keyboard.current;
                return (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                    || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            }
        }

        // satırlar arasında: -1 yukarı, +1 aşağı, 0 yok
        public static int Vertical
        {
            get
            {
                Keyboard k = Keyboard.current;
                Gamepad g = Gamepad.current;
                if ((k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame))
                    || (g != null && (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame)))
                    return -1;
                if ((k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame))
                    || (g != null && (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame)))
                    return 1;
                return 0;
            }
        }

        // kaydırıcı ve anahtar: -1 sola, +1 sağa
        public static int Horizontal
        {
            get
            {
                Keyboard k = Keyboard.current;
                Gamepad g = Gamepad.current;
                if ((k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame))
                    || (g != null && (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame)))
                    return -1;
                if ((k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame))
                    || (g != null && (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame)))
                    return 1;
                return 0;
            }
        }
    }
}
