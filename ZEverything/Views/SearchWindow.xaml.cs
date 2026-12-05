using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Graphics;
using ZEverything.Config;
using ZEverything.Models;
using ZEverything.Repos;
using ZEverything.Services;

namespace ZEverything.Views;

public sealed partial class SearchWindow : Window
{
    private readonly EverythingSdk _sdk;
    private readonly ConfigStore _configStore;
    private readonly ObservableCollection<SearchResult> _results = new();
    private readonly DispatcherTimer _debounce;
    private int _queryVersion;

    public SearchWindow(EverythingSdk sdk, ConfigStore configStore)
    {
        _sdk = sdk;
        _configStore = configStore;
        InitializeComponent();

        ResultsList.ItemsSource = _results;
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _debounce.Tick += Debounce_Tick;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        ResizeWindow();
        SetWindowIcon();

        AppWindow.Closing += AppWindow_Closing;
    }

    public void SetQuery(SearchQuery query)
    {
        var text = query.ToEverythingQuery();
        AppTitleBar.Title = string.IsNullOrWhiteSpace(query.DisplayName) ? "ZEverything" : query.DisplayName;
        SearchBox.Text = text;
        SearchBox.SelectionStart = text.Length;
        var config = _configStore.Load();
        config.LastQuery = text;
        _configStore.Save(config);
        _ = RunSearchAsync();
    }

    private void ResizeWindow()
    {
        var config = _configStore.Load();
        var hwnd = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        var scale = GetDpiForWindow(hwnd) / 96.0;
        AppWindow.Resize(new SizeInt32(
            (int)(config.WindowWidth * scale),
            (int)(config.WindowHeight * scale)));
    }

    private void SetWindowIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "zeverything.ico");
            var hwnd = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
            var icon = LoadImageW(IntPtr.Zero, path, 1, 32, 32, 0x0010);
            if (icon != IntPtr.Zero)
            {
                SendMessage(hwnd, 0x0080, (IntPtr)1, icon);
            }
        }
        catch (Exception)
        {
            // 图标缺失不影响搜索。
        }
    }

    private void AppWindow_Closing(Microsoft.UI.Windowing.AppWindow sender, AppWindowClosingEventArgs args)
    {
        args.Cancel = true;
        AppWindow.Hide();
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        _ = RunSearchAsync();
    }

    private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            _debounce.Stop();
            _ = RunSearchAsync();
        }
        else if (e.Key == Windows.System.VirtualKey.Escape)
        {
            AppWindow.Hide();
        }
        else
        {
            _debounce.Stop();
            _debounce.Start();
        }
    }

    private void Debounce_Tick(object? sender, object e)
    {
        _debounce.Stop();
        _ = RunSearchAsync();
    }

    private async Task RunSearchAsync()
    {
        var version = ++_queryVersion;
        var query = SearchBox.Text.Trim();
        StatusText.Text = "正在搜索…";

        var max = _configStore.Load().MaxResults;
        var sdk = _sdk;
        var results = await Task.Run(() => sdk.Query(query, max));

        if (version != _queryVersion)
        {
            return;
        }

        _results.Clear();
        foreach (var result in results)
        {
            _results.Add(result);
        }

        StatusText.Text = _sdk.IsAvailable
            ? $"{results.Count} 个结果 · Everything {_sdk.Version}"
            : "Everything 未运行或未安装，无法查询。";
    }

    private void ResultsList_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (ResultsList.SelectedItem is not SearchResult result)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = result.FullPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            StatusText.Text = $"打开失败：{ex.Message}";
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImageW(IntPtr hinst, string name, uint type, int cx, int cy, uint load);
}
