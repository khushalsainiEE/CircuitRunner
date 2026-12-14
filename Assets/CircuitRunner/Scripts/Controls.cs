using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CircuitRunner
{
    // All input in one place. Works with both Unity input systems, and can be driven by the automated
    // test through Controls.Sim (simulated keys) so it can really jump, fly, phase and shoot.
    public static class Controls
    {
        // ---------- simulated input (automated tests only) ----------
        public static class Sim
        {
            public static bool active;
            public static float x;          // -1 left, 0 none, 1 right
            public static bool jumpHeld;
            // A press counts for exactly one frame (the next one), like a real key's "pressed this frame".
            static int jumpFrame = -1, fireFrame = -1, abilityFrame = -1, skipFrame = -1;
            static int Next => Time.frameCount + 1;

            public static void Reset() { x = 0f; jumpHeld = false; jumpFrame = fireFrame = abilityFrame = skipFrame = -1; }
            public static void PressJump() { jumpFrame = Next; jumpHeld = true; }
            public static void PressFire() => fireFrame = Next;
            public static void PressAbility() => abilityFrame = Next;
            public static void PressSpace() { skipFrame = Next; PressJump(); } // Space is both skip and jump
            internal static bool Now(int frame) => Time.frameCount == frame;
            internal static bool TakeJump() => Now(jumpFrame);
            internal static bool TakeFire() => Now(fireFrame);
            internal static bool TakeAbility() => Now(abilityFrame);
            internal static bool TakeSkip() => Now(skipFrame);
        }

        public static float Horizontal() => Sim.active ? Sim.x : RealHorizontal();
        public static bool JumpPressed() => Sim.active ? Sim.TakeJump() : RealJumpPressed();
        public static bool JumpHeld() => Sim.active ? Sim.jumpHeld : RealJumpHeld();
        public static bool Fire() => Sim.active ? Sim.TakeFire() : RealFire();
        public static bool UseAbility() => Sim.active ? Sim.TakeAbility() : RealUseAbility();
        public static bool Confirm() => !Sim.active && RealConfirm();
        public static bool Back() => !Sim.active && RealBack();
        public static bool Pause() => !Sim.active && RealPause();
        public static bool Up() => !Sim.active && RealUp();
        public static bool Down() => !Sim.active && RealDown();
        public static bool Left() => !Sim.active && RealLeft();
        public static bool Right() => !Sim.active && RealRight();
        public static bool AnyKey() => !Sim.active && RealAnyKey();
        public static bool SkipHeld() => !Sim.active && RealSkipHeld();
        public static bool SkipPressed() => Sim.active ? Sim.TakeSkip() : RealSkipPressed();
        public static bool Restart() => !Sim.active && RealRestart();
        public static bool ToggleMusic() => !Sim.active && RealToggleMusic();
        public static bool ToggleDebug() => !Sim.active && RealToggleDebug();
        public static bool Screenshot() => !Sim.active && RealScreenshot();

#if ENABLE_INPUT_SYSTEM
        static Keyboard K => Keyboard.current;
        static float RealHorizontal()
        {
            if (K == null) return 0f;
            float x = 0f;
            if (K.aKey.isPressed || K.leftArrowKey.isPressed) x -= 1f;
            if (K.dKey.isPressed || K.rightArrowKey.isPressed) x += 1f;
            return x;
        }
        static bool RealJumpPressed() => K != null && (K.spaceKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame || K.upArrowKey.wasPressedThisFrame);
        static bool RealJumpHeld() => K != null && (K.spaceKey.isPressed || K.wKey.isPressed || K.upArrowKey.isPressed);
        static bool RealConfirm() => K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame);
        static bool RealBack() => K != null && (K.escapeKey.wasPressedThisFrame || K.backspaceKey.wasPressedThisFrame);
        static bool RealPause() => K != null && (K.escapeKey.wasPressedThisFrame || K.pKey.wasPressedThisFrame);
        static bool RealUp() => K != null && (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame);
        static bool RealDown() => K != null && (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame);
        static bool RealLeft() => K != null && (K.leftArrowKey.wasPressedThisFrame || K.aKey.wasPressedThisFrame);
        static bool RealRight() => K != null && (K.rightArrowKey.wasPressedThisFrame || K.dKey.wasPressedThisFrame);
        static bool RealAnyKey() => (K != null && K.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        static bool RealSkipHeld() => K != null && K.spaceKey.isPressed;
        static bool RealSkipPressed() => K != null && K.spaceKey.wasPressedThisFrame;
        static bool RealFire() => K != null && (K.xKey.wasPressedThisFrame || K.jKey.wasPressedThisFrame);
        static bool RealUseAbility() => K != null && (K.leftShiftKey.wasPressedThisFrame || K.rightShiftKey.wasPressedThisFrame || K.kKey.wasPressedThisFrame);
        static bool RealRestart() => K != null && K.rKey.wasPressedThisFrame;
        static bool RealToggleMusic() => K != null && K.mKey.wasPressedThisFrame;
        static bool RealToggleDebug() => K != null && K.f1Key.wasPressedThisFrame;
        static bool RealScreenshot() => K != null && K.f12Key.wasPressedThisFrame;
#else
        static float RealHorizontal()
        {
            float x = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            return x;
        }
        static bool RealJumpPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        static bool RealJumpHeld() => Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        static bool RealConfirm() => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        static bool RealBack() => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
        static bool RealPause() => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        static bool RealUp() => Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        static bool RealDown() => Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        static bool RealLeft() => Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
        static bool RealRight() => Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
        static bool RealAnyKey() => Input.anyKeyDown;
        static bool RealSkipHeld() => Input.GetKey(KeyCode.Space);
        static bool RealSkipPressed() => Input.GetKeyDown(KeyCode.Space);
        static bool RealFire() => Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.J);
        static bool RealUseAbility() => Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.K);
        static bool RealRestart() => Input.GetKeyDown(KeyCode.R);
        static bool RealToggleMusic() => Input.GetKeyDown(KeyCode.M);
        static bool RealToggleDebug() => Input.GetKeyDown(KeyCode.F1);
        static bool RealScreenshot() => Input.GetKeyDown(KeyCode.F12);
#endif
    }
}
