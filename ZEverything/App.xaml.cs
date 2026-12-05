using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using ZEverything.Config;
using ZEverything.Models;
using ZEverything.Repos;
using ZEverything.Runtime;
using ZEverything.Services;
using ZEverything.Views;

namespace ZEverything;

public partial class App : Application
{
    public static string[] LaunchArgs { get; set; } = Array.Empty<string>();

    private readonly EverythingSdk _sdk;
    private readonly ConfigStore _configStore;
    private readonly TakeoverService _takeoverService;
    private readonly DispatcherQueue _dispatcher;
    private SingleInstanceService? _singleInstance;
    private TrayIcon? _tray;
    private StatusWindow? _statusWindow;
    private SearchWindow? _searchWindow;
    private OptionsWindow? _optionsWindow;
    private TrayMenuWindow? _trayMenu;

    public App()
    {
        LaunchArgs = LaunchArgs.Length == 0 ? Environment.GetCommandLineArgs()[1..] : LaunchArgs;
        _dispatcher = DispatcherQueue.GetForCurrentThread()
                      ?? throw new InvalidOperationException("没有可用的 UI 调度器。");
        _sdk = new EverythingSdk();
        _configStore = new ConfigStore();
        var exePath = Environment.ProcessPath ?? "ZEverything.exe";
        _takeoverService = new TakeoverService(
            _configStore,
            new SearchProtocolStore(exePath),
            new IndexServiceManager());
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            OnLaunchedCore(args);
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex);
            throw;
        }
    }

    private void OnLaunchedCore(LaunchActivatedEventArgs args)
    {
        var searchUrl = ExtractSearchUrl(LaunchArgs);
        _singleInstance = new SingleInstanceService(url => _dispatcher.TryEnqueue(() => OpenSearch(url)));

        if (!_singleInstance.IsPrimary)
        {
            if (searchUrl is not null)
            {
                _singleInstance.TryForward(searchUrl);
            }

            Exit();
            return;
        }

        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "zeverything.ico");
        _trayMenu = new TrayMenuWindow(
            HandleTrayCommand,
            () => _takeoverService.IsTakenOver,
            () => _takeoverService.CanEnableIndex);
        _tray = new TrayIcon(
            iconPath,
            "ZEverything · Everything 搜索代理",
            () => _dispatcher.TryEnqueue(OpenStatus),
            (x, y) => _dispatcher.TryEnqueue(() => _trayMenu.ShowAt(x, y)));

        _statusWindow = new StatusWindow(GetStatus, OpenSearchBlank, ToggleTakeover, ToggleIndex);
        _optionsWindow = new OptionsWindow(_configStore, _takeoverService);

        if (searchUrl is not null)
        {
            OpenSearch(searchUrl);
        }
        else
        {
            _statusWindow.Activate();
        }
    }

    private static string? ExtractSearchUrl(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "--search-url", StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1].Trim().Trim('"');
            }
        }

        return null;
    }

    private RuntimeStatus GetStatus() => new(
        _takeoverService.IsTakenOver,
        _takeoverService.IndexState,
        _sdk.IsAvailable,
        SafeGet(() => _sdk.DatabaseLoaded),
        _sdk.Version,
        string.Empty);

    private static bool SafeGet(Func<bool> getter)
    {
        try
        {
            return getter();
        }
        catch (Exception)
        {
            return false;
        }
    }

    private string ToggleTakeover()
    {
        var success = _takeoverService.IsTakenOver
            ? _takeoverService.Disable(out var message)
            : _takeoverService.Enable(out message);
        _tray?.SetTip(success ? "ZEverything · 已接管" : "ZEverything · 未接管");
        return message;
    }

    private string ToggleIndex()
    {
        var enable = !_takeoverService.IndexState.IsFullyDisabled;
        var success = _takeoverService.SetIndex(enable, out var message);
        if (success)
        {
            _statusWindow?.Refresh();
        }

        return message;
    }

    private void HandleTrayCommand(string command)
    {
        switch (command)
        {
            case "status": OpenStatus(); break;
            case "search": OpenSearchBlank(); break;
            case "takeover": ToggleTakeover(); break;
            case "enableIndex": ToggleIndex(); break;
            case "exit": ExitApp(); break;
        }
    }

    private void OpenStatus() => _statusWindow?.Activate();

    private void OpenOptions() => _optionsWindow?.Activate();

    private void OpenSearchBlank() => OpenSearch(string.Empty);

    private void OpenSearch(string url)
    {
        _searchWindow ??= new SearchWindow(_sdk, _configStore, OpenOptions, ExitApp);
        var query = string.IsNullOrWhiteSpace(url)
            ? new SearchQuery(_configStore.Load().LastQuery, null, "ZEverything")
            : SearchUrlParser.Parse(url);
        _searchWindow.SetQuery(query);
        _searchWindow.Activate();
    }

    private void ExitApp()
    {
        _tray?.Dispose();
        _singleInstance?.Dispose();
        Exit();
    }
}
