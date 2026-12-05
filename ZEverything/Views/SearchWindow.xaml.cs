using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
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
    private readonly TakeoverService _takeoverService;
    private readonly Action _exitApp;
    private readonly ObservableCollection<SearchResult> _results = new();
    private readonly DispatcherTimer _debounce;
    private int _queryVersion;
    private List<SearchResult> _allResults = new();
    private string _sortKey = "name";
    private bool _sortDescending;
    private string _filter = string.Empty;
    private bool _loadingSettings;

    public SearchWindow(
        EverythingSdk sdk,
        ConfigStore configStore,
        TakeoverService takeoverService,
        Action exitApp)
    {
        _sdk = sdk;
        _configStore = configStore;
        _takeoverService = takeoverService;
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

        ExtendsContentIntoTitleBar = false;
        ResizeWindow();
        SetWindowIcon();
        AppWindow.Closing += (_, args) =>
        {
            args.Cancel = true;
            AppWindow.Hide();
        };
        UpdateChips();
        LoadSettings();
        RefreshTakeover();
    }

    private void LoadSettings()
    {
        _loadingSettings = true;
        try
        {
            var config = _configStore.Load();
            SettingsMaxResultsBox.Value = config.MaxResults;
            SettingsCaseCheck.IsChecked = config.MatchCase;
            SettingsPathCheck.IsChecked = config.MatchPath;
            SettingsWordCheck.IsChecked = config.WholeWord;
            SettingsRegexCheck.IsChecked = config.Regex;
            SettingsBookmarkText.Text = $"书签：{config.Bookmarks.Count}";
            SettingsEngineText.Text = $"引擎：{(_sdk.IsAvailable ? $"Everything {_sdk.Version}" : "未运行")}\n数据库：{(_sdk.DatabaseLoaded ? "已加载" : "未加载")}";
            SettingsConfigPathText.Text = $"配置文件：{_configStore.Path}";
        }
        finally
        {
            _loadingSettings = false;
        }
    }

    private void SaveSettings()
    {
        if (_loadingSettings)
        {
            return;
        }
        var config = _configStore.Load();
        config.MaxResults = (int)SettingsMaxResultsBox.Value;
        config.MatchCase = SettingsCaseCheck.IsChecked == true;
        config.MatchPath = SettingsPathCheck.IsChecked == true;
        config.WholeWord = SettingsWordCheck.IsChecked == true;
        config.Regex = SettingsRegexCheck.IsChecked == true;
        _configStore.Save(config);
        MatchCaseButton.IsChecked = config.MatchCase;
        MatchPathButton.IsChecked = config.MatchPath;
        WholeWordButton.IsChecked = config.WholeWord;
        RegexButton.IsChecked = config.Regex;
        UpdateChips();
    }

    private void SettingNumber_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args) => SaveSettings();

    private void SettingCheck_Click(object sender, RoutedEventArgs e) => SaveSettings();

    private void SettingsCategoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SettingsCategoryList.SelectedItem is not ListViewItem item)
        {
            return;
        }

        var tag = item.Tag as string ?? "search";
        SettingsTitle.Text = item.Content as string ?? "设置";
        SettingsSearchPanel.Visibility = tag == "search" ? Visibility.Visible : Visibility.Collapsed;
        SettingsUiPanel.Visibility = tag == "ui" ? Visibility.Visible : Visibility.Collapsed;
        SettingsIndexPanel.Visibility = tag == "index" ? Visibility.Visible : Visibility.Collapsed;
        SettingsHistoryPanel.Visibility = tag == "history" ? Visibility.Visible : Visibility.Collapsed;
        SettingsAdvancedPanel.Visibility = tag == "advanced" ? Visibility.Visible : Visibility.Collapsed;
        SettingsAboutPanel.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "index" || tag == "history")
        {
            LoadSettings();
        }
    }

    private void RefreshTakeover()
    {
        var state = _takeoverService.IndexState;
        TakeoverStatusText.Text = $"协议接管：{(_takeoverService.IsTakenOver ? "已接管" : "未接管")}\nWindows 索引：{state.StartState} / {state.RunState}";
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
        TakeoverStatusText.Text = message;
        RefreshTakeover();
        if (!ok)
        {
            TakeoverSwitch.IsOn = _takeoverService.IsTakenOver;
        }
    }

    private void EnableIndex_Click(object sender, RoutedEventArgs e)
    {
        _takeoverService.SetIndex(true, out var message);
        TakeoverStatusText.Text = message;
        RefreshTakeover();
    }

    private void DisableIndex_Click(object sender, RoutedEventArgs e)
    {
        _takeoverService.SetIndex(false, out var message);
        TakeoverStatusText.Text = message;
        RefreshTakeover();
    }

    private void RootNav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
        {
            SelectPage(tag);
        }
    }

    internal void SelectPage(string tag)
    {
        UIElement page = tag switch
        {
            "page.takeover" => TakeoverPage,
            "page.settings" => SettingsPage,
            _ => EverythingPage
        };
        EverythingPage.Visibility = ReferenceEquals(page, EverythingPage) ? Visibility.Visible : Visibility.Collapsed;
        TakeoverPage.Visibility = ReferenceEquals(page, TakeoverPage) ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = ReferenceEquals(page, SettingsPage) ? Visibility.Visible : Visibility.Collapsed;
        if (ReferenceEquals(page, TakeoverPage)) RefreshTakeover();
        if (ReferenceEquals(page, SettingsPage)) LoadSettings();
    }

    public void SetQuery(SearchQuery query)
    {
        var text = query.ToEverythingQuery();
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
            (int)(Math.Max(config.WindowWidth, 900) * scale),
            (int)(Math.Max(config.WindowHeight, 600) * scale)));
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

    private void OptionToggle_Click(object sender, RoutedEventArgs e)
    {
        UpdateChips();
        _ = RunSearchAsync();
    }

    private void UpdateChips()
    {
        CaseChip.Visibility = MatchCaseButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PathChip.Visibility = MatchPathButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        WordChip.Visibility = WholeWordButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        RegexChip.Visibility = RegexButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task RunSearchAsync()
    {
        var version = ++_queryVersion;
        var query = BuildQuery();
        StatusText.Text = "正在搜索…";

        var config = _configStore.Load();
        var sdk = _sdk;
        var results = await Task.Run(() => sdk.Query(
            query,
            config.MaxResults,
            MatchCaseButton.IsChecked == true,
            MatchPathButton.IsChecked == true,
            WholeWordButton.IsChecked == true,
            RegexButton.IsChecked == true));

        if (version != _queryVersion)
        {
            return;
        }

        _allResults = results.ToList();
        ApplySort();
        var folders = _allResults.Count(r => r.IsFolder);
        StatusText.Text = _sdk.IsAvailable
            ? $"{_allResults.Count} 个项目 · {folders} 个文件夹 · Everything {_sdk.Version}"
            : "Everything 未运行或未安装，无法查询。";
    }

    private string BuildQuery()
    {
        var text = SearchBox.Text.Trim();
        return string.IsNullOrEmpty(_filter) ? text : $"{text} {_filter}".Trim();
    }

    private void ApplySort()
    {
        IEnumerable<SearchResult> sorted = _sortKey switch
        {
            "path" => _allResults.OrderBy(r => r.FullPath, StringComparer.OrdinalIgnoreCase),
            "size" => _allResults.OrderBy(r => r.Size),
            "modified" => _allResults.OrderBy(r => r.Modified ?? DateTime.MinValue),
            "created" => _allResults.OrderBy(r => r.Created ?? DateTime.MinValue),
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
    private void SortCreated_Click(object sender, RoutedEventArgs e) => SetSort("created");

    private void SetSort(string key)
    {
        _sortDescending = _sortKey == key && !_sortDescending;
        _sortKey = key;
        ApplySort();
    }

    private void FilterButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            _filter = button.Tag as string ?? string.Empty;
            _ = RunSearchAsync();
        }
    }

    private void Chip_Click(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, CaseChip)) MatchCaseButton.IsChecked = false;
        if (ReferenceEquals(sender, PathChip)) MatchPathButton.IsChecked = false;
        if (ReferenceEquals(sender, WordChip)) WholeWordButton.IsChecked = false;
        if (ReferenceEquals(sender, RegexChip)) RegexButton.IsChecked = false;
        UpdateChips();
        _ = RunSearchAsync();
    }

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item)
        {
            DispatchCommand(item.Tag as string ?? string.Empty, item.Text);
        }
    }

    private void DispatchCommand(string tag, string label)
    {
        switch (tag)
        {
            case "cmd.matchCase": Toggle(MatchCaseButton); break;
            case "cmd.matchPath": Toggle(MatchPathButton); break;
            case "cmd.wholeWord": Toggle(WholeWordButton); break;
            case "cmd.regex": Toggle(RegexButton); break;
            case "cmd.filterBar": FilterBar.Visibility = FilterBar.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; break;
            case "cmd.options": SelectPage("page.settings"); break;
            case "cmd.exit": _exitApp(); break;
            case "cmd.copyPath":
                if (ResultsList.SelectedItem is SearchResult selected)
                {
                    CopyToClipboard(selected.FullPath);
                }
                break;
            case "cmd.export": ExportResults(); break;
            case "cmd.addBookmark": AddBookmark(); break;
            default: HandleAdvancedCommand(tag, label); break;
        }
    }

    private void Toggle(ToggleButton button)
    {
        button.IsChecked = button.IsChecked != true;
        UpdateChips();
        _ = RunSearchAsync();
    }

    private void ExportResults()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "results.csv");
            var lines = new List<string> { "Name,Path,IsFolder,Size,Modified,Created" };
            foreach (var result in _allResults)
            {
                lines.Add($"\"{result.Name}\",\"{result.FullPath}\",{result.IsFolder},{result.Size},\"{result.ModifiedText}\",\"{result.CreatedText}\"");
            }
            File.WriteAllLines(path, lines);
            StatusText.Text = $"已导出 {_allResults.Count} 条到 {path}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"导出失败：{ex.Message}";
        }
    }

    private void AddBookmark()
    {
        var config = _configStore.Load();
        config.Bookmarks.Add(SearchBox.Text.Trim());
        _configStore.Save(config);
        StatusText.Text = $"已添加书签，共 {config.Bookmarks.Count} 个。";
    }

    private void ResultsList_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e) => OpenSelected();

    private void ResultsList_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (ResultsList.SelectedItem is not SearchResult result)
        {
            return;
        }

        var flyout = new MenuFlyout();
        AddMenu("打开", () => Launch(result.FullPath));
        AddMenu("打开所在文件夹", () => Launch(result.IsFolder ? result.FullPath : Path.GetDirectoryName(result.FullPath) ?? string.Empty));
        AddMenu("复制完整路径", () => CopyToClipboard(result.FullPath));
        AddMenu("复制文件名", () => CopyToClipboard(result.Name));
        flyout.ShowAt(ResultsList, e.GetPosition(ResultsList));

        void AddMenu(string text, Action action)
        {
            var item = new MenuFlyoutItem { Text = text };
            item.Click += (_, _) => action();
            flyout.Items.Add(item);
        }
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

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImageW(IntPtr hinst, string name, uint type, int cx, int cy, uint load);
}
