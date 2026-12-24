using UnityEngine;
using UnityEngine.InputSystem;

namespace Street
{
    /// Keyboard + mouse + gamepad in one place. AutoTest can drive the same values.
    public static class Controls
    {
        public static bool Auto;
        public static Vector2 aMove, aLook;
        public static bool aAim, aFire, aHold, aReload, aSprint, aTurn, aJump, aMelee, aFit, aDodge, aRage, aNext, aCrouch, aPin,
            aGrab, aKick;
        public static int aSlot = -1;
        public static float Sensitivity = 0.09f;

        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;

        public static Vector2 Move
        {
            get
            {
                if (Auto) return aMove;
                var v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1;
                    if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1;
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1;
                }
                if (G != null) v += G.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1);
            }
        }

        public static Vector2 Look
        {
            get
            {
                if (Auto) return aLook;
                var v = Vector2.zero;
                if (M != null && Cursor.lockState == CursorLockMode.Locked) v += M.delta.ReadValue() * Sensitivity;
                if (G != null) v += G.rightStick.ReadValue() * (170 * Time.unscaledDeltaTime);
                return v;
            }
        }

        public static bool Aim => Auto ? aAim : (M != null && M.rightButton.isPressed) || (G != null && G.leftTrigger.isPressed);
        public static bool Fire => Auto ? aFire : Click || (G != null && G.rightTrigger.wasPressedThisFrame);
        public static bool FireHeld => Auto ? aHold || aFire : (M != null && M.leftButton.isPressed)
            || (G != null && G.rightTrigger.isPressed);
        public static bool Reload => Auto ? aReload : (K != null && K.rKey.wasPressedThisFrame)
            || (G != null && G.buttonWest.wasPressedThisFrame);
        /// Space, whoever hears it first.
        static bool Space => Spacebar.Mine ? Spacebar.Pressed : K != null && K.spaceKey.wasPressedThisFrame;

        static float forwardAt = -9;
        static int dashFrame = -1;
        static bool dash;
        /// W twice: she runs until it is let go, for hands that need Shift for something else.
        static bool Dash
        {
            get
            {
                if (K == null || dashFrame == Time.frameCount) return dash;
                dashFrame = Time.frameCount;
                if (K.wKey.wasPressedThisFrame)
                {
                    dash = Time.unscaledTime - forwardAt < 0.3f;
                    forwardAt = Time.unscaledTime;
                }
                else if (!K.wKey.isPressed) dash = false;
                return dash;
            }
        }
        public static bool Sprint => Auto ? aSprint : Dash || (K != null && K.leftShiftKey.isPressed)
            || (G != null && G.leftStickButton.isPressed);
        public static bool Turn => Auto ? aTurn : (K != null && K.fKey.wasPressedThisFrame)
            || (G != null && G.rightStickButton.wasPressedThisFrame);
        public static bool Jump => Auto ? aJump : Space || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool Melee => Auto ? aMelee : (K != null && K.vKey.wasPressedThisFrame)
            || (M != null && M.middleButton.wasPressedThisFrame) || (G != null && G.buttonEast.wasPressedThisFrame);
        public static bool Fit => Auto ? aFit : (K != null && K.eKey.wasPressedThisFrame)
            || (G != null && G.buttonNorth.wasPressedThisFrame);
        public static bool Dodge => Auto ? aDodge : (K != null && K.leftCtrlKey.wasPressedThisFrame)
            || (G != null && G.leftShoulder.wasPressedThisFrame);
        /// Down behind a cover, or up again.
        public static bool Crouch => Auto ? aCrouch : (K != null && K.cKey.wasPressedThisFrame)
            || (G != null && G.dpad.down.wasPressedThisFrame);
        public static bool Rage => Auto ? aRage : (K != null && K.xKey.wasPressedThisFrame) || (G != null && G.dpad.up.wasPressedThisFrame);
        /// Ends the break between waves early.
        public static bool Next => Auto ? aNext : (K != null && K.nKey.wasPressedThisFrame)
            || (G != null && G.dpad.right.wasPressedThisFrame && !Player.I.Toss.Handy);
        /// A rice grenade: held to aim, thrown when let go.
        public static bool Pin => Auto ? aPin : (K != null && K.gKey.isPressed) || (G != null && G.dpad.left.isPressed);
        public static bool PinDown => !Auto && ((K != null && K.gKey.wasPressedThisFrame)
            || (G != null && G.dpad.left.wasPressedThisFrame));
        /// Picks up whatever lies there, throws whatever she holds.
        public static bool Grab => Auto ? aGrab : (K != null && K.tKey.wasPressedThisFrame)
            || (G != null && G.dpad.right.wasPressedThisFrame);
        /// The other map, on the title screen.
        public static bool Map => !Auto && ((K != null && K.nKey.wasPressedThisFrame) || (G != null && G.selectButton.wasPressedThisFrame));
        public static bool Last => !Auto && K != null && K.qKey.wasPressedThisFrame;
        public static bool Bag => !Auto && ((K != null && K.tabKey.wasPressedThisFrame)
            || (G != null && G.selectButton.wasPressedThisFrame));
        public static bool Mute => !Auto && K != null && K.mKey.wasPressedThisFrame;
        public static bool Pause => !Auto && ((K != null && K.escapeKey.wasPressedThisFrame)
            || (G != null && G.startButton.wasPressedThisFrame));
        public static bool Click => !Auto && M != null && M.leftButton.wasPressedThisFrame;
        public static bool Enter => !Auto && ((Space || (K != null && K.enterKey.wasPressedThisFrame))
            || (G != null && G.buttonSouth.wasPressedThisFrame));
        public static bool Confirm => Click || Enter;

        /// Number key: 0 = pistol, 1 = the heavy weapon (on the title 1..3 = shotgun, rifle, swords). For the bot: the weapon itself.
        public static int Slot
        {
            get
            {
                if (Auto) return aSlot;
                int d = Digit;
                return d < 4 ? d : -1;
            }
        }
        /// 0..5 for the keys 1..6, otherwise -1.
        public static int Digit
        {
            get
            {
                if (Auto || K == null) return -1;
                return K.digit1Key.wasPressedThisFrame ? 0 : K.digit2Key.wasPressedThisFrame ? 1 : K.digit3Key.wasPressedThisFrame ? 2
                    : K.digit4Key.wasPressedThisFrame ? 3 : K.digit5Key.wasPressedThisFrame ? 4 : K.digit6Key.wasPressedThisFrame ? 5 : -1;
            }
        }

        /// Wheel or right shoulder: the other weapon.
        public static int Cycle
        {
            get
            {
                if (Auto) return 0;
                float s = M != null ? M.scroll.ReadValue().y : 0;
                if (s != 0) return s > 0 ? -1 : 1;
                return G != null && G.rightShoulder.wasPressedThisFrame ? 1 : 0;
            }
        }

        /// One step on the weapon cards.
        public static Vector2Int Step
        {
            get
            {
                var v = Vector2Int.zero;
                if (Auto) return v;
                if (K != null)
                {
                    if (K.dKey.wasPressedThisFrame || K.rightArrowKey.wasPressedThisFrame) v.x++;
                    if (K.aKey.wasPressedThisFrame || K.leftArrowKey.wasPressedThisFrame) v.x--;
                    if (K.sKey.wasPressedThisFrame || K.downArrowKey.wasPressedThisFrame) v.y++;
                    if (K.wKey.wasPressedThisFrame || K.upArrowKey.wasPressedThisFrame) v.y--;
                }
                if (G != null)
                {
                    if (G.dpad.right.wasPressedThisFrame) v.x++;
                    if (G.dpad.left.wasPressedThisFrame) v.x--;
                    if (G.dpad.down.wasPressedThisFrame) v.y++;
                    if (G.dpad.up.wasPressedThisFrame) v.y--;
                }
                return v;
            }
        }
        public static Vector2 Pointer => M != null ? M.position.ReadValue() : new Vector2(-1, -1);
        public static bool PointerMoved => !Auto && M != null && M.delta.ReadValue().sqrMagnitude > 0.5f;
    }

    public static class Layers
    {
        public const int Player = 8, Enemy = 9, Ragdoll = 10, Debris = 11, Thin = 12, Fallen = 13;
        /// Buildings and ground push the camera; thin things (poles, trees, machines) only stop bodies and pellets.
        public const int Walls = 1 << 0, World = Walls | 1 << Thin;
        /// Everybody who can still be hurt, on his feet or thrown off them.
        public const int Foe = 1 << Enemy | 1 << Fallen, Shootable = World | Foe;
    }
}
