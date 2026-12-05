using System.Diagnostics;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using ZEverything.Models;
using ZEverything.Runtime;
using ZEverything.Services;

namespace ZEverything.Views;

public sealed partial class StatusWindow : Window
{
    private readonly Func<RuntimeStatus> _getStatus;
    private readonly Action _onOpenSearch;
    private readonly Func<string> _onToggleTakeover;
    private readonly Func<string> _onToggleIndex;
    private string _message = string.Empty;
    private readonly WindowShellHelper _shell;

    public StatusWindow(
        Func<RuntimeStatus> getStatus,
        Action onOpenSearch,
        Func<string> onToggleTakeover,
        Func<string> onToggleIndex)
    {
        _getStatus = getStatus;
        _onOpenSearch = onOpenSearch;
        _onToggleTakeover = onToggleTakeover;
        _onToggleIndex = onToggleIndex;

        InitializeComponent();
        _shell = new WindowShellHelper(
            this,
            AppTitleBar,
            Path.Combine(AppContext.BaseDirectory, "Assets", "z-everything.ico"),
            480,
            320);

        var hwnd = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        var scale = WindowShellHelper.GetScale(hwnd);
        AppWindow.Resize(new SizeInt32((int)(560 * scale), (int)(520 * scale)));
        AppWindow.Closing += (_, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };

        Refresh();
    }

    public void Refresh()
    {
        var status = _getStatus();
        TakeoverText.Text = status.IsTakenOver ? "已接管 search: / search-ms:" : "未接管（系统默认）";

        var start = status.Index.StartState switch
        {
            IndexStartState.Disabled => "已禁用",
            IndexStartState.Manual => "手动",
            IndexStartState.Automatic => "自动",
            IndexStartState.DelayedAutomatic => "自动（延迟启动）",
            _ => "未知"
        };
        var run = status.Index.RunState switch
        {
            ServiceRunState.Running => "运行中",
            ServiceRunState.Stopped => "已停止",
            _ => "未知"
        };
        IndexText.Text = $"{start} · {run}";

        EverythingText.Text = status.EverythingAvailable ? $"运行中 · {status.Version}" : "未安装或未运行";
        DatabaseText.Text = status.DatabaseLoaded ? "已加载" : "未加载";

        ToggleTakeoverButton.Content = status.IsTakenOver ? "取消接管" : "启用接管";
        ToggleIndexButton.IsEnabled = status.IsTakenOver == false;
        MessageText.Text = string.IsNullOrEmpty(_message) ? status.Message : _message;
    }

    private void OpenSearchButton_Click(object sender, RoutedEventArgs e) => _onOpenSearch();

    private void ToggleTakeoverButton_Click(object sender, RoutedEventArgs e)
    {
        _message = _onToggleTakeover();
        MessageText.Text = _message;
        Refresh();
    }

    private void ToggleIndexButton_Click(object sender, RoutedEventArgs e)
    {
        _message = _onToggleIndex();
        MessageText.Text = _message;
        Refresh();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => AppWindow.Hide();
}
