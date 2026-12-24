using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace Street
{
    /// Space belongs to the game while its window is in front: programs that listen for Shift + Space or Ctrl + Space
    /// in the whole system (dictation, launchers) do not hear it. This is the keyboard hook that Microsoft suggests to games for
    /// switching off the Windows key. It looks at one key only, keeps nothing, and lets go as soon as another window is in front.
    [DefaultExecutionOrder(-1000)] public class Spacebar : MonoBehaviour
    {
        /// The hook works; if not, the game reads Space the usual way.
        public static bool Mine { get; private set; }
        /// Pressed since the last frame.
        public static bool Pressed { get; private set; }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        delegate IntPtr Hook(int code, IntPtr message, IntPtr data);

        [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr window; public uint message; public IntPtr w, l; public uint time; public int x, y, extra; }

        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookExW(int kind, Hook f, IntPtr module, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")] static extern int GetMessageW(out Msg m, IntPtr window, uint from, uint to);
        [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr window, IntPtr id, uint every, IntPtr f);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string name);

        const int KeyDown = 0x100, KeyUp = 0x101, SysKeyDown = 0x104, SysKeyUp = 0x105, WinL = 0x5B, WinR = 0x5C;
        static readonly Hook callback = Heard;   // a field, so that the collector leaves it alone
        static IntPtr hook;
        static int key = 0x20, presses, seen;
        static bool down, anywhere;
        static uint self;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Begin()
        {
            // The test has no window and must not touch the real Space: it listens to F24, wherever it is pressed.
            anywhere = Array.IndexOf(Environment.GetCommandLineArgs(), "-keytest") > 0;
            if (anywhere)
                key = 0x87;
            else if (Application.isBatchMode) return;
            self = GetCurrentProcessId();
            var g = new GameObject("Spacebar");
            g.AddComponent<Spacebar>();
            DontDestroyOnLoad(g);
            // A thread of its own: a slow frame must not hold up the keyboard of the whole computer.
            new Thread(Listen) { IsBackground = true, Name = "Spacebar", Priority = System.Threading.ThreadPriority.Highest }.Start();
        }

        static void Listen()
        {
            Take();
            // The newest hook is asked first. Taken again now and then, it stays in front of programs started later.
            SetTimer(IntPtr.Zero, IntPtr.Zero, 1500, IntPtr.Zero);
            while (GetMessageW(out _, IntPtr.Zero, 0, 0) > 0)
                if (Front || !Mine) Take();
        }

        static void Take()
        {
            var old = hook;
            hook = SetWindowsHookExW(13, callback, GetModuleHandleW(null), 0);
            if (old != IntPtr.Zero) UnhookWindowsHookEx(old);
            Mine = hook != IntPtr.Zero;
        }

        static bool Front
        {
            get
            {
                if (anywhere) return true;
                GetWindowThreadProcessId(GetForegroundWindow(), out uint p);
                return p == self;
            }
        }

        [AOT.MonoPInvokeCallback(typeof(Hook))] static IntPtr Heard(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0 && Marshal.ReadInt32(data) == key)
            {
                int m = (int)message;
                if (m == KeyUp || m == SysKeyUp)
                {
                    // Only the release of a press that was kept: the system must not think that Space is still held.
                    if (down)
                    {
                        down = false;
                        return (IntPtr)1;
                    }
                }
                else if (down)
                    return (IntPtr)1;
                else if ((m == KeyDown || m == SysKeyDown) && Front && GetAsyncKeyState(WinL) >= 0 && GetAsyncKeyState(WinR) >= 0)
                {
                    down = true;
                    Interlocked.Increment(ref presses);
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }

        void Update()
        {
            int n = presses;
            Pressed = n != seen;
            seen = n;
            if (anywhere && Pressed) Debug.Log($"[Spacebar] press {n}, mine {Mine}");
        }

        void OnApplicationQuit()
        {
            if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
        }
#endif
    }
}
