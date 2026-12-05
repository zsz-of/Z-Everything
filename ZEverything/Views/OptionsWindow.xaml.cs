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
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Closing += (_, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };

        var hwnd = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        var scale = GetDpiForWindow(hwnd) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(640 * scale), (int)(620 * scale)));
        LoadConfig();
        RefreshStatus();
    }

    public event EventHandler? OptionsApplied;

    private void LoadConfig()
    {
        MaxResultsBox.Value = _config.MaxResults;
        WidthBox.Value = _config.WindowWidth;
        HeightBox.Value = _config.WindowHeight;
        MatchCaseCheck.IsChecked = _config.MatchCase;
        MatchPathCheck.IsChecked = _config.MatchPath;
        WholeWordCheck.IsChecked = _config.WholeWord;
        RegexCheck.IsChecked = _config.Regex;
    }

    private void RefreshStatus()
    {
        var state = _takeoverService.IndexState;
        var start = state.StartState.ToString();
        var run = state.RunState.ToString();
        StatusText.Text = $"协议接管：{(_takeoverService.IsTakenOver ? "已接管" : "未接管")}\nWindows 索引：{start} / {run}";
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
