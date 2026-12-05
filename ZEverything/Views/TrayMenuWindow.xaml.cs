using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Windows.Graphics;

namespace ZEverything.Views;

/// <summary>托盘右键菜单：用 WinUI 3 MenuFlyout 替代 Win32 原生菜单。</summary>
public sealed partial class TrayMenuWindow : Window
{
    private readonly MenuFlyout _flyout;
    private readonly Func<bool> _isTakenOver;
    private readonly Func<bool> _canEnableIndex;

    public TrayMenuWindow(
        Action<string> command,
        Func<bool> isTakenOver,
        Func<bool> canEnableIndex)
    {
        _isTakenOver = isTakenOver;
        _canEnableIndex = canEnableIndex;
        InitializeComponent();

        AppWindow.Resize(new SizeInt32(1, 1));
        AppWindow.IsShownInSwitchers = false;
        AppWindow.Closing += (_, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };

        _flyout = new MenuFlyout();
        _flyout.Closed += (_, _) => AppWindow.Hide();
        AddItem("查看运行状态", "status");
        AddItem("打开搜索", "search");
        _flyout.Items.Add(new MenuFlyoutSeparator());
        AddItem("接管搜索协议", "takeover");
        AddItem("启用 Windows 索引", "enableIndex");
        _flyout.Items.Add(new MenuFlyoutSeparator());
        AddItem("退出", "exit");

        void AddItem(string text, string id)
        {
            var item = new MenuFlyoutItem { Text = text, Tag = id };
            item.Click += (_, _) => command(id);
            _flyout.Items.Add(item);
        }
    }

    public void ShowAt(int screenX, int screenY)
    {
        AppWindow.Move(new PointInt32(screenX, screenY));
        Activate();

        var takeoverItem = _flyout.Items.OfType<MenuFlyoutItem>().FirstOrDefault(i => (string?)i.Tag == "takeover");
        if (takeoverItem is not null)
        {
            takeoverItem.Text = _isTakenOver() ? "取消接管搜索协议" : "接管搜索协议";
        }

        var indexItem = _flyout.Items.OfType<MenuFlyoutItem>().FirstOrDefault(i => (string?)i.Tag == "enableIndex");
        if (indexItem is not null)
        {
            var enabled = _canEnableIndex();
            indexItem.Text = enabled ? "启用 Windows 索引" : "启用 Windows 索引（需先取消接管）";
            indexItem.IsEnabled = enabled;
        }

        _flyout.ShowAt(Anchor, new Point(0, 0));
    }
}
