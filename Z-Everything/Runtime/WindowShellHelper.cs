using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinRT.Interop;

namespace ZEverything.Runtime;

/// <summary>
/// WinUI 3 原生外壳助手：标题栏一体化 + DPI 感知的最小窗口尺寸。
/// 每个窗口各持有一个实例，委托作为实例字段存活，避免被 GC 回收。
/// </summary>
public sealed class WindowShellHelper
{
    private const double BaseDpi = 96.0;
    private const uint WmGetMinMaxInfo = 0x0024;
    private const uint WmDpiChanged = 0x02E0;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public Point Reserved;
        public Point MaxSize;
        public Point MaxPosition;
        public Point MinTrackSize;
        public Point MaxTrackSize;
    }

    private delegate int SubclassProc(
        IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam,
        IntPtr idSubclass, IntPtr refData);

    private readonly double _minWidthEpx;
    private readonly double _minHeightEpx;
    private SubclassProc? _subclassProc;
    private int _minWidthPx;
    private int _minHeightPx;

    public WindowShellHelper(
        Window window,
        TitleBar titleBar,
        string iconPath,
        double minWidthEpx,
        double minHeightEpx)
    {
        _minWidthEpx = minWidthEpx;
        _minHeightEpx = minHeightEpx;

        window.ExtendsContentIntoTitleBar = true;
        window.SetTitleBar(titleBar);
        window.AppWindow.SetIcon(iconPath);

        var hwnd = WindowNative.GetWindowHandle(window);
        RecomputeMinSize(hwnd);
        _subclassProc = OnSubclass;
        SetWindowSubclass(hwnd, _subclassProc, IntPtr.Zero, IntPtr.Zero);
    }

    public static double GetScale(IntPtr hwnd) => GetDpiForWindow(hwnd) / BaseDpi;

    private void RecomputeMinSize(IntPtr hwnd)
    {
        var scale = GetScale(hwnd);
        _minWidthPx = (int)Math.Ceiling(_minWidthEpx * scale);
        _minHeightPx = (int)Math.Ceiling(_minHeightEpx * scale);
    }

    private int OnSubclass(
        IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam,
        IntPtr idSubclass, IntPtr refData)
    {
        if (msg == WmDpiChanged)
        {
            RecomputeMinSize(hwnd);
        }
        else if (msg == WmGetMinMaxInfo)
        {
            var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            info.MinTrackSize = new Point { X = _minWidthPx, Y = _minHeightPx };
            Marshal.StructureToPtr(info, lParam, false);
            return 0;
        }

        return DefSubclassProc(hwnd, msg, wParam, lParam);
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("comctl32.dll", SetLastError = true)]
    private static extern bool SetWindowSubclass(
        IntPtr hwnd, SubclassProc proc, IntPtr idSubclass, IntPtr refData);

    [DllImport("comctl32.dll")]
    private static extern int DefSubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
}
