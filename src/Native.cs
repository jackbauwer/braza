// Ligações diretas com o Windows: janela, OpenGL, áudio (WASAPI) e Media Foundation.
using System;
using System.Runtime.InteropServices;
using System.Security;

[SuppressUnmanagedCodeSecurity]
static unsafe class W
{
    public delegate IntPtr WndProcD(IntPtr h, uint m, IntPtr w, IntPtr l);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASSEX
    {
        public int cbSize; public uint style; public IntPtr lpfnWndProc; public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszMenuName;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
        public IntPtr hIconSm;
    }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; public uint p; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)]
    public struct PFD
    {
        public ushort nSize, nVersion; public uint dwFlags;
        public byte iPixelType, cColorBits, cRedBits, cRedShift, cGreenBits, cGreenShift, cBlueBits, cBlueShift, cAlphaBits, cAlphaShift;
        public byte cAccumBits, cAccumRedBits, cAccumGreenBits, cAccumBlueBits, cAccumAlphaBits, cDepthBits, cStencilBits, cAuxBuffers, iLayerType, bReserved;
        public uint dwLayerMask, dwVisibleMask, dwDamageMask;
    }

    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern ushort RegisterClassExW(ref WNDCLASSEX c);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowExW(uint ex, string cls, string name, uint st, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr lp);
    [DllImport("user32")] public static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32")] public static extern int PeekMessageW(MSG* m, IntPtr h, uint a, uint b, uint r);
    [DllImport("user32")] public static extern int TranslateMessage(MSG* m);
    [DllImport("user32")] public static extern IntPtr DispatchMessageW(MSG* m);
    [DllImport("user32")] public static extern int ShowWindow(IntPtr h, int c);
    [DllImport("user32")] public static extern int DestroyWindow(IntPtr h);
    [DllImport("user32")] public static extern int SetForegroundWindow(IntPtr h);
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] public static extern IntPtr SetFocus(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [DllImport("user32")] public static extern int ClientToScreen(IntPtr h, POINT* p);
    [DllImport("user32")] public static extern int GetClientRect(IntPtr h, RECT* r);
    [DllImport("user32")] public static extern int SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32")] public static extern int SetProcessDPIAware();
    [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32")] public static extern IntPtr LoadCursorW(IntPtr h, IntPtr id);
    [DllImport("user32")] public static extern IntPtr SetCursor(IntPtr c);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int MessageBoxW(IntPtr h, string t, string c, uint f);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int EnumDisplaySettingsW(string dev, int i, byte* dm);
    [DllImport("gdi32")] public static extern int ChoosePixelFormat(IntPtr dc, PFD* p);
    [DllImport("gdi32")] public static extern int SetPixelFormat(IntPtr dc, int i, PFD* p);
    [DllImport("gdi32")] public static extern int SwapBuffers(IntPtr dc);
    [DllImport("kernel32")] public static extern IntPtr GetModuleHandleW(IntPtr n);
    [DllImport("kernel32")] public static extern int QueryPerformanceCounter(long* v);
    [DllImport("kernel32")] public static extern int QueryPerformanceFrequency(long* v);
    [DllImport("kernel32")] public static extern IntPtr CreateEventW(IntPtr a, int man, int ini, IntPtr n);
    [DllImport("kernel32")] public static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32")] public static extern int CloseHandle(IntPtr h);
    [DllImport("kernel32")] public static extern uint SetThreadExecutionState(uint f);
    [DllImport("winmm")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport("avrt", CharSet = CharSet.Unicode)] public static extern IntPtr AvSetMmThreadCharacteristicsW(string n, uint* idx);
    [DllImport("ole32")] public static extern int CoCreateInstance(Guid* c, IntPtr o, uint ctx, Guid* i, void** r);
    [DllImport("ole32")] public static extern int CoInitializeEx(IntPtr r, uint f);

    [DllImport("mfplat")] public static extern int MFStartup(uint v, uint f);
    [DllImport("mfplat")] public static extern int MFCreateMediaType(void** t);
    [DllImport("mfreadwrite", CharSet = CharSet.Unicode)] public static extern int MFCreateSourceReaderFromURL(string url, IntPtr attr, void** r);

    static long qpf;
    public static double Now()
    {
        long v; if (qpf == 0) { long f; QueryPerformanceFrequency(&f); qpf = f; }
        QueryPerformanceCounter(&v); return (double)v / qpf;
    }
}

[SuppressUnmanagedCodeSecurity]
static unsafe class GL
{
    const string D = "opengl32";
    [DllImport(D)] public static extern IntPtr wglCreateContext(IntPtr dc);
    [DllImport(D)] public static extern int wglMakeCurrent(IntPtr dc, IntPtr rc);
    [DllImport(D, CharSet = CharSet.Ansi)] public static extern IntPtr wglGetProcAddress(string n);
    [DllImport(D)] public static extern void glViewport(int x, int y, int w, int h);
    [DllImport(D)] public static extern void glEnable(uint c);
    [DllImport(D)] public static extern void glDisable(uint c);
    [DllImport(D)] public static extern void glBlendFunc(uint a, uint b);
    [DllImport(D)] public static extern void glMatrixMode(uint m);
    [DllImport(D)] public static extern void glLoadIdentity();
    [DllImport(D)] public static extern void glOrtho(double l, double r, double b, double t, double n, double f);
    [DllImport(D)] public static extern void glGenTextures(int n, uint* t);
    [DllImport(D)] public static extern void glDeleteTextures(int n, uint* t);
    [DllImport(D)] public static extern void glBindTexture(uint t, uint id);
    [DllImport(D)] public static extern void glTexParameteri(uint t, uint p, int v);
    [DllImport(D)] public static extern void glTexImage2D(uint t, int lv, int inf, int w, int h, int bd, uint f, uint ty, void* p);
    [DllImport(D)] public static extern void glEnableClientState(uint a);
    [DllImport(D)] public static extern void glVertexPointer(int s, uint t, int st, void* p);
    [DllImport(D)] public static extern void glTexCoordPointer(int s, uint t, int st, void* p);
    [DllImport(D)] public static extern void glColorPointer(int s, uint t, int st, void* p);
    [DllImport(D)] public static extern void glDrawArrays(uint m, int f, int n);
    [DllImport(D)] public static extern void glReadPixels(int x, int y, int w, int h, uint f, uint t, void* p);
    [DllImport(D)] public static extern void glReadBuffer(uint b);
    [DllImport(D)] public static extern void glPixelStorei(uint p, int v);
    [DllImport(D)] public static extern IntPtr glGetString(uint n);
    [DllImport(D)] public static extern uint glGetError();
    [DllImport(D)] public static extern void glFinish();
    public static string Str(uint n) { return Marshal.PtrToStringAnsi(glGetString(n)) ?? "?"; }
}
