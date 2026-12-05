using System.Runtime.InteropServices;

namespace ZEverything.Runtime;

/// <summary>托盘图标：Shell_NotifyIcon + 隐藏 Win32 窗口，独立消息循环；右键菜单交给 WinUI 3 窗口。</summary>
public sealed class TrayIcon : IDisposable
{
    private const uint WmTrayIcon = 0x0800;
    private const uint WmRButtonUp = 0x0205;
    private const uint WmLButtonUp = 0x0202;
    private const uint NifMessage = 0x0001;
    private const uint NifIcon = 0x0002;
    private const uint NifTip = 0x0004;
    private const uint NifShowTip = 0x0080;
    private const uint NimAdd = 0x0000;
    private const uint NimModify = 0x0001;
    private const uint NimDelete = 0x0002;

    private readonly Action _onLeftClick;
    private readonly Action<int, int> _showMenu;
    private readonly string _iconPath;
    private readonly string _tip;
    private readonly Thread _thread;
    private readonly WndProcDelegate _wndProc;

    private IntPtr _hwnd;
    private IntPtr _icon;
    private NOTIFYICONDATA _data;
    private bool _disposed;

    public TrayIcon(
        string iconPath,
        string tip,
        Action onLeftClick,
        Action<int, int> showMenu)
    {
        _iconPath = iconPath;
        _tip = tip;
        _onLeftClick = onLeftClick;
        _showMenu = showMenu;
        _wndProc = WndProc;

        _thread = new Thread(MessageLoop)
        {
            IsBackground = true,
            Name = "Z-Everything-Tray"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    public void SetTip(string tip)
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        _data.szTip = tip;
        NativeMethods.Shell_NotifyIcon(NimModify, ref _data);
    }

    private void MessageLoop()
    {
        var instance = NativeMethods.GetModuleHandle(IntPtr.Zero);
        var windowClass = new WNDCLASS
        {
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = instance,
            lpszClassName = "Z-Everything-TrayWindow"
        };

        NativeMethods.RegisterClassW(ref windowClass);
        _hwnd = NativeMethods.CreateWindowExW(
            0,
            windowClass.lpszClassName,
            "Z-Everything",
            0,
            0, 0, 0, 0,
            IntPtr.Zero,
            IntPtr.Zero,
            instance,
            IntPtr.Zero);

        _icon = NativeMethods.LoadImageW(
            IntPtr.Zero,
            _iconPath,
            1,
            16,
            16,
            0x0000 | 0x0010);

        _data = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NifMessage | NifIcon | NifTip | NifShowTip,
            uCallbackMessage = WmTrayIcon,
            hIcon = _icon,
            szTip = _tip
        };
        NativeMethods.Shell_NotifyIcon(NimAdd, ref _data);
        SetTip(_tip);

        while (NativeMethods.GetMessageW(out var message, IntPtr.Zero, 0, 0) > 0)
        {
            NativeMethods.TranslateMessage(ref message);
            NativeMethods.DispatchMessageW(ref message);
        }
    }

    private IntPtr WndProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WmTrayIcon)
        {
            switch ((uint)lParam)
            {
                case WmLButtonUp:
                    _onLeftClick();
                    break;
                case WmRButtonUp:
                    NativeMethods.GetCursorPos(out var point);
                    _showMenu(point.X, point.Y);
                    break;
            }

            return IntPtr.Zero;
        }

        return NativeMethods.DefWindowProcW(hwnd, message, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_hwnd != IntPtr.Zero)
        {
            NativeMethods.Shell_NotifyIcon(NimDelete, ref _data);
            if (_icon != IntPtr.Zero)
            {
                NativeMethods.DestroyIcon(_icon);
            }
        }
    }

    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASS
    {
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern short RegisterClassW(ref WNDCLASS lpWndClass);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern IntPtr CreateWindowExW(
            uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
            int x, int y, int width, int height,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        internal static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        internal static extern int GetMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        internal static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        internal static extern IntPtr DispatchMessageW(ref MSG lpMsg);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern IntPtr LoadImageW(IntPtr hinst, string lpszName, uint type, int cx, int cy, uint fuLoad);

        [DllImport("user32.dll")]
        internal static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("shell32.dll")]
        internal static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

        [DllImport("user32.dll")]
        internal static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("kernel32.dll")]
        internal static extern IntPtr GetModuleHandle(IntPtr lpModuleName);
    }
}
