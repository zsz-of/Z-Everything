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
    private readonly Action _openOptions;
    private readonly Action _exitApp;
    private readonly ObservableCollection<SearchResult> _results = new();
    private readonly DispatcherTimer _debounce;
    private int _queryVersion;
    private List<SearchResult> _allResults = new();
    private string _sortKey = "name";
    private bool _sortDescending;

    public SearchWindow(
        EverythingSdk sdk,
        ConfigStore configStore,
        Action openOptions,
        Action exitApp)
    {
        _sdk = sdk;
        _configStore = configStore;
        _openOptions = openOptions;
        _exitApp = exitApp;
        InitializeComponent();

        var config = _configStore.Load();
        MatchCaseButton.IsChecked = config.MatchCase;
        MatchPathButton.IsChecked = config.MatchPath;
        WholeWordButton.IsChecked = config.WholeWord;
        RegexButton.IsChecked = config.Regex;

        ResultsList.ItemsSource = _results;
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _debounce.Tick += Debounce_Tick;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        ResizeWindow();
        SetWindowIcon();
        AppWindow.Closing += (_, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };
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
            (int)(Math.Max(config.WindowWidth, 720) * scale),
            (int)(Math.Max(config.WindowHeight, 480) * scale)));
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

    private void OptionToggle_Click(object sender, RoutedEventArgs e) => _ = RunSearchAsync();

    private async Task RunSearchAsync()
    {
        var version = ++_queryVersion;
        var query = SearchBox.Text.Trim();
        StatusText.Text = "正在搜索…";

        var config = _configStore.Load();
        var sdk = _sdk;
        var matchCase = MatchCaseButton.IsChecked == true;
        var matchPath = MatchPathButton.IsChecked == true;
        var wholeWord = WholeWordButton.IsChecked == true;
        var regex = RegexButton.IsChecked == true;
        var results = await Task.Run(() => sdk.Query(query, config.MaxResults, matchCase, matchPath, wholeWord, regex));

        if (version != _queryVersion)
        {
            return;
        }

        _allResults = results.ToList();
        ApplySort();
        var folderCount = _allResults.Count(r => r.IsFolder);
        StatusText.Text = _sdk.IsAvailable
            ? $"{_allResults.Count} 个项目 · {folderCount} 个文件夹 · Everything {_sdk.Version}"
            : "Everything 未运行或未安装，无法查询。";
    }

    private void ApplySort()
    {
        IEnumerable<SearchResult> sorted = _sortKey switch
        {
            "path" => _allResults.OrderBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase),
            "size" => _allResults.OrderBy(r => r.Size),
            "modified" => _allResults.OrderBy(r => r.Modified ?? DateTime.MinValue),
            _ => _allResults.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
        };
        if (_sortDescending)
        {
            sorted = sorted.Reverse();
        }

        _results.Clear();
        foreach (var result in sorted)
        {
            _results.Add(result);
        }
    }

    private void SortName_Click(object sender, RoutedEventArgs e) => SetSort("name");
    private void SortPath_Click(object sender, RoutedEventArgs e) => SetSort("path");
    private void SortSize_Click(object sender, RoutedEventArgs e) => SetSort("size");
    private void SortModified_Click(object sender, RoutedEventArgs e) => SetSort("modified");

    private void SetSort(string key)
    {
        _sortDescending = _sortKey == key && !_sortDescending;
        _sortKey = key;
        ApplySort();
    }

    private void ResultsList_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e) => OpenSelected();

    private void OpenSelected_Click(object sender, RoutedEventArgs e) => OpenSelected();

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ResultsList.SelectedItem is not SearchResult result)
        {
            return;
        }

        Launch(result.IsFolder ? result.FullPath : Path.GetDirectoryName(result.FullPath) ?? string.Empty);
    }

    private void OpenSelected()
    {
        if (ResultsList.SelectedItem is SearchResult result)
        {
            Launch(result.FullPath);
        }
    }

    private static void Launch(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch (Exception)
        {
            // 路径不存在或未关联程序时静默失败。
        }
    }

    private void CopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (ResultsList.SelectedItem is SearchResult result)
        {
            CopyToClipboard(result.FullPath);
        }
    }

    private void CopyName_Click(object sender, RoutedEventArgs e)
    {
        if (ResultsList.SelectedItem is SearchResult result)
        {
            CopyToClipboard(result.Name);
        }
    }

    private static async void CopyToClipboard(string text)
    {
        try
        {
            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(text);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
            await Task.CompletedTask;
        }
        catch (Exception)
        {
            // 剪贴板被占用时忽略。
        }
    }

    private void Search_Click(object sender, RoutedEventArgs e) => _ = RunSearchAsync();

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        _ = RunSearchAsync();
    }

    private void Options_Click(object sender, RoutedEventArgs e) => _openOptions();

    private void About_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "ZEverything · 使用 Everything 1.5 索引与搜索语法";
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => _exitApp();

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImageW(IntPtr hinst, string name, uint type, int cx, int cy, uint load);
}
