using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IstanbulGolgeleri
{
    /// <summary>Oyunda kullanılan tuşlar. Hem yeni Input System hem eski Input Manager ile çalışır.</summary>
    public enum GKey
    {
        W, A, S, D, Q, E, Z, X, C, F, H, K, L, R, V,
        Alpha1, Alpha2, Alpha3, G,
        Up, Down, Left, Right,
        F5, F9, Space, Escape, Tab, LeftShift,
        T, J, I, Enter, F1, F8, Backspace, F2, N, LeftCtrl, M, P, B, O
    }

    /// <summary>
    /// Girdi katmanı. Unity 6 projeleri varsayılan olarak yeni Input System paketini kullanır,
    /// eski projeler Input Manager'ı. Bu sınıf ikisini de destekler.
    /// </summary>
    public static class GameInput
    {
        static Vector2 lastMouse;
        static int lastMouseFrame = -1;

#if ENABLE_INPUT_SYSTEM
        static Key Map(GKey k)
        {
            switch (k)
            {
                case GKey.W: return Key.W;
                case GKey.A: return Key.A;
                case GKey.S: return Key.S;
                case GKey.D: return Key.D;
                case GKey.Q: return Key.Q;
                case GKey.E: return Key.E;
                case GKey.Z: return Key.Z;
                case GKey.X: return Key.X;
                case GKey.C: return Key.C;
                case GKey.F: return Key.F;
                case GKey.H: return Key.H;
                case GKey.K: return Key.K;
                case GKey.L: return Key.L;
                case GKey.R: return Key.R;
                case GKey.V: return Key.V;
                case GKey.Alpha1: return Key.Digit1;
                case GKey.Alpha2: return Key.Digit2;
                case GKey.Alpha3: return Key.Digit3;
                case GKey.G: return Key.G;
                case GKey.Up: return Key.UpArrow;
                case GKey.Down: return Key.DownArrow;
                case GKey.Left: return Key.LeftArrow;
                case GKey.Right: return Key.RightArrow;
                case GKey.F5: return Key.F5;
                case GKey.F9: return Key.F9;
                case GKey.Space: return Key.Space;
                case GKey.Escape: return Key.Escape;
                case GKey.Tab: return Key.Tab;
                case GKey.T: return Key.T;
                case GKey.J: return Key.J;
                case GKey.I: return Key.I;
                case GKey.Enter: return Key.Enter;
                case GKey.F1: return Key.F1;
                case GKey.F8: return Key.F8;
                case GKey.Backspace: return Key.Backspace;
                case GKey.F2: return Key.F2;
                case GKey.N: return Key.N;
                case GKey.LeftCtrl: return Key.LeftCtrl;
                case GKey.M: return Key.M;
                case GKey.P: return Key.P;
                case GKey.B: return Key.B;
                case GKey.O: return Key.O;
                default: return Key.LeftShift;
            }
        }

        public static bool Down(GKey k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].wasPressedThisFrame; }
        public static bool Held(GKey k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].isPressed; }
        public static Vector2 MousePosition { get { var m = Mouse.current; return m != null ? m.position.ReadValue() : Vector2.zero; } }
        public static bool LeftDown { get { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; } }
        public static bool RightDown { get { var m = Mouse.current; return m != null && m.rightButton.wasPressedThisFrame; } }
        public static bool MiddleHeld { get { var m = Mouse.current; return m != null && m.middleButton.isPressed; } }
        public static float Scroll { get { var m = Mouse.current; if (m == null) return 0f; float y = m.scroll.ReadValue().y; return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y); } }
#else
        static KeyCode Map(GKey k)
        {
            switch (k)
            {
                case GKey.W: return KeyCode.W;
                case GKey.A: return KeyCode.A;
                case GKey.S: return KeyCode.S;
                case GKey.D: return KeyCode.D;
                case GKey.Q: return KeyCode.Q;
                case GKey.E: return KeyCode.E;
                case GKey.Z: return KeyCode.Z;
                case GKey.X: return KeyCode.X;
                case GKey.C: return KeyCode.C;
                case GKey.F: return KeyCode.F;
                case GKey.H: return KeyCode.H;
                case GKey.K: return KeyCode.K;
                case GKey.L: return KeyCode.L;
                case GKey.R: return KeyCode.R;
                case GKey.V: return KeyCode.V;
                case GKey.Alpha1: return KeyCode.Alpha1;
                case GKey.Alpha2: return KeyCode.Alpha2;
                case GKey.Alpha3: return KeyCode.Alpha3;
                case GKey.G: return KeyCode.G;
                case GKey.Up: return KeyCode.UpArrow;
                case GKey.Down: return KeyCode.DownArrow;
                case GKey.Left: return KeyCode.LeftArrow;
                case GKey.Right: return KeyCode.RightArrow;
                case GKey.F5: return KeyCode.F5;
                case GKey.F9: return KeyCode.F9;
                case GKey.Space: return KeyCode.Space;
                case GKey.Escape: return KeyCode.Escape;
                case GKey.Tab: return KeyCode.Tab;
                case GKey.T: return KeyCode.T;
                case GKey.J: return KeyCode.J;
                case GKey.I: return KeyCode.I;
                case GKey.Enter: return KeyCode.Return;
                case GKey.F1: return KeyCode.F1;
                case GKey.F8: return KeyCode.F8;
                case GKey.Backspace: return KeyCode.Backspace;
                case GKey.F2: return KeyCode.F2;
                case GKey.N: return KeyCode.N;
                case GKey.LeftCtrl: return KeyCode.LeftControl;
                case GKey.M: return KeyCode.M;
                case GKey.P: return KeyCode.P;
                case GKey.B: return KeyCode.B;
                case GKey.O: return KeyCode.O;
                default: return KeyCode.LeftShift;
            }
        }

        public static bool Down(GKey k) { return Input.GetKeyDown(Map(k)); }
        public static bool Held(GKey k) { return Input.GetKey(Map(k)); }
        public static Vector2 MousePosition { get { return Input.mousePosition; } }
        public static bool LeftDown { get { return Input.GetMouseButtonDown(0); } }
        public static bool RightDown { get { return Input.GetMouseButtonDown(1); } }
        public static bool MiddleHeld { get { return Input.GetMouseButton(2); } }
        public static float Scroll { get { float y = Input.mouseScrollDelta.y; return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y); } }
#endif

        /// <summary>Bir önceki kareye göre fare hareketi (piksel).</summary>
        public static Vector2 MouseDelta
        {
            get
            {
                Vector2 p = MousePosition;
                if (lastMouseFrame != Time.frameCount - 1) lastMouse = p;
                Vector2 d = p - lastMouse;
                lastMouse = p;
                lastMouseFrame = Time.frameCount;
                return d;
            }
        }
    }
}
