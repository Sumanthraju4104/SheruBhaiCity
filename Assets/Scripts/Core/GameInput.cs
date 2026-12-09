using UnityEngine;
using UnityEngine.InputSystem;

namespace SheruBhai
{
    /// <summary>
    /// Single source of input for the game. Touch UI writes to the Ui* fields,
    /// the keyboard/mouse are read here, so the game is playable on a PC for testing and on Android.
    /// Keyboard: WASD move, Space/F fire, E interact, R reload, Q switch weapon, right-mouse-drag look.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        public static Vector2 UiMove;
        public static bool UiFire;
        // driving pedals (on-screen): steer left/right on the left side, accelerator/reverse on the right side
        public static bool DriveLeft, DriveRight, DriveGas, DriveRev, DriveNitro, DriveUp, DriveDown, DriveBrake, DriveSprint;
        public static Vector2 UiLook;           // accumulated drag pixels, consumed every frame
        static bool pendInteract, pendReload, pendSwitch, pendJump, pendHorn;

        public static Vector2 Move { get; private set; }
        public static bool Fire { get; private set; }
        public static bool InteractPressed { get; private set; }
        public static bool ReloadPressed { get; private set; }
        public static bool SwitchPressed { get; private set; }
        public static bool JumpPressed { get; private set; }
        public static bool HornPressed { get; private set; }
        public static bool Nitro { get; private set; }
        public static bool Brake { get; private set; }
        /// <summary>Sprint: the SPRINT button, or holding the joystick pushed fully forward for 3 seconds.</summary>
        public static bool Sprint { get; private set; }
        static float pushTime;
        static bool sprintLatched;
        public static bool SprintOn => sprintLatched;      // sprint mode is on (he sprints whenever he moves)
        /// <summary>SPRINT button: tap to switch sprint mode on/off. Once on it stays on, even when the joystick is released, until tapped again.</summary>
        public static void ToggleSprint() { sprintLatched = !sprintLatched; }
        public static bool FlyUp { get; private set; }
        public static bool FlyDown { get; private set; }
        public static Vector2 LookDelta { get; private set; }
        public static bool Blocked;             // true while a menu is open

        public static void PressInteract() { pendInteract = true; }
        public static void PressReload() { pendReload = true; }
        public static void PressSwitch() { pendSwitch = true; }
        public static void PressJump() { pendJump = true; }
        public static void PressHorn() { pendHorn = true; }

        void Update()
        {
            var kb = Keyboard.current;
            var ms = Mouse.current;

            Vector2 mv = UiMove;
            bool fire = UiFire;
            bool inter = pendInteract, rel = pendReload, sw = pendSwitch, jump = pendJump, horn = pendHorn;
            Vector2 look = UiLook;
            pendInteract = pendReload = pendSwitch = pendJump = pendHorn = false;
            bool nitro = DriveNitro, up = DriveUp, down = DriveDown, brake = DriveBrake;
            UiLook = Vector2.zero;

            if (DriveLeft || DriveRight || DriveGas || DriveRev)
                mv = new Vector2((DriveRight ? 1 : 0) - (DriveLeft ? 1 : 0), (DriveGas ? 1 : 0) - (DriveRev ? 1 : 0));

            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                float y = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                if (x != 0 || y != 0) mv = new Vector2(x, y).normalized;
                if (kb.spaceKey.isPressed || kb.fKey.isPressed) fire = true;
                if (kb.eKey.wasPressedThisFrame) inter = true;
                if (kb.rKey.wasPressedThisFrame) rel = true;
                if (kb.qKey.wasPressedThisFrame) sw = true;
                if (kb.hKey.wasPressedThisFrame) horn = true;
                if (kb.nKey.isPressed) nitro = true;
                if (kb.bKey.isPressed) brake = true;
                if (kb.zKey.isPressed) up = true;
                if (kb.xKey.isPressed) down = true;
                if (kb.jKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame) jump = true;
            }
            if (ms != null && ms.rightButton.isPressed)
                look += ms.delta.ReadValue();

            if (Blocked) { mv = Vector2.zero; fire = false; inter = rel = sw = jump = horn = nitro = up = down = brake = false; look = Vector2.zero; }

            Move = Vector2.ClampMagnitude(mv, 1f);
            float mag = Move.magnitude;
            float udt = Time.unscaledDeltaTime;
            if (mag > 0.85f && Move.y > 0.6f) pushTime += udt;
            else pushTime = 0f;
            if (pushTime >= 3f) sprintLatched = true;      // holding the stick fully forward for 3 s switches sprint mode on
            Sprint = !Blocked && mag > 0.15f && sprintLatched;
            Fire = fire;
            InteractPressed = inter;
            ReloadPressed = rel;
            SwitchPressed = sw;
            JumpPressed = jump;
            HornPressed = horn;
            Nitro = nitro; FlyUp = up; FlyDown = down; Brake = brake;
            LookDelta = look;
        }
    }
}
