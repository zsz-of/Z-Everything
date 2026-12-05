using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using ZEverything.Config;
using ZEverything.Services;

namespace ZEverything.Views;

public sealed partial class OptionsWindow : Window
{
    private readonly ConfigStore _configStore;
    private readonly TakeoverService _takeoverService;
    private AppConfig _config;

    public OptionsWindow(ConfigStore configStore, TakeoverService takeoverService)
    {
        _configStore = configStore;
        _takeoverService = takeoverService;
        _config = configStore.Load();

        InitializeComponent();
        ExtendsContentIntoTitleBar = false;
        AppWindow.Closing += (_, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };

        var hwnd = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        var scale = GetDpiForWindow(hwnd) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(900 * scale), (int)(720 * scale)));
        LoadConfig();
        RefreshStatus();
        ShowPage("general");
    }

    public event EventHandler? OptionsApplied;

    private static readonly Dictionary<string, (string Title, string PanelName)> Pages = new()
    {
        ["general"] = ("常规", "PageGeneral"),
        ["ui"] = ("UI", "PageUi"),
        ["home"] = ("主页", "PageHome"),
        ["search"] = ("搜索", "PageSearch"),
        ["results"] = ("结果", "PageResults"),
        ["view"] = ("查看", "PageView"),
        ["context"] = ("上下文菜单", "PageContext"),
        ["fonts"] = ("字体和颜色", "PageFonts"),
        ["keyboard"] = ("键盘", "PageKeyboard"),
        ["history"] = ("历史", "PageHistory"),
        ["index"] = ("索引 / Windows 索引劫持", "PageIndex"),
        ["folders"] = ("文件夹", "PageFolders"),
        ["exclude"] = ("排除", "PageExclude"),
        ["advanced"] = ("高级", "PageAdvanced"),
        ["about"] = ("关于", "PageAbout")
    };

    private void OptionsNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
        {
            ShowPage(tag);
        }
    }

    private void ShowPage(string tag)
    {
        if (!Pages.TryGetValue(tag, out var page))
        {
            return;
        }

        PageTitle.Text = page.Title;
        foreach (var (_, (_, panelName)) in Pages)
        {
            var field = GetType().GetField(panelName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field?.GetValue(this) is UIElement panel)
            {
                panel.Visibility = panelName == page.PanelName ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }

    private void LoadConfig()
    {
        MaxResultsBox.Value = _config.MaxResults;
        WidthBox.Value = _config.WindowWidth;
        HeightBox.Value = _config.WindowHeight;
        MatchCaseCheck.IsChecked = _config.MatchCase;
        MatchPathCheck.IsChecked = _config.MatchPath;
        WholeWordCheck.IsChecked = _config.WholeWord;
        RegexCheck.IsChecked = _config.Regex;
        BookmarkCountText.Text = $"书签：{_config.Bookmarks.Count}";
    }

    private void RefreshStatus()
    {
        var state = _takeoverService.IndexState;
        StatusText.Text = $"协议接管：{(_takeoverService.IsTakenOver ? "已接管" : "未接管")}\nWindows 索引：{state.StartState} / {state.RunState}";
        TakeoverSwitch.IsOn = _takeoverService.IsTakenOver;
        EnableIndexButton.IsEnabled = _takeoverService.CanEnableIndex;
    }

    private void TakeoverSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (_takeoverService.IsTakenOver == TakeoverSwitch.IsOn)
        {
            return;
        }

        var ok = TakeoverSwitch.IsOn
            ? _takeoverService.Enable(out var message)
            : _takeoverService.Disable(out message);
        StatusText.Text = message;
        RefreshStatus();
        if (!ok)
        {
            TakeoverSwitch.IsOn = _takeoverService.IsTakenOver;
        }
    }

    private void EnableIndex_Click(object sender, RoutedEventArgs e)
    {
        _takeoverService.SetIndex(true, out var message);
        StatusText.Text = message;
        RefreshStatus();
    }

    private void DisableIndex_Click(object sender, RoutedEventArgs e)
    {
        _takeoverService.SetIndex(false, out var message);
        StatusText.Text = message;
        RefreshStatus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        _config.MaxResults = (int)MaxResultsBox.Value;
        _config.WindowWidth = WidthBox.Value;
        _config.WindowHeight = HeightBox.Value;
        _config.MatchCase = MatchCaseCheck.IsChecked == true;
        _config.MatchPath = MatchPathCheck.IsChecked == true;
        _config.WholeWord = WholeWordCheck.IsChecked == true;
        _config.Regex = RegexCheck.IsChecked == true;
        _configStore.Save(_config);
        OptionsApplied?.Invoke(this, EventArgs.Empty);
        AppWindow.Hide();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _config = _configStore.Load();
        LoadConfig();
        AppWindow.Hide();
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
