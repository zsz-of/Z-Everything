using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using ZEverything.Repos;

namespace ZEverything;

internal static class CrashLog
{
    public static void Write(Exception exception)
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "crash.log");
            File.AppendAllText(path, $"{DateTime.Now:O}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // 诊断失败不能影响主流程。
        }
    }
}

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        global::WinRT.ComWrappersSupport.InitializeComWrappers();

        ZEverything.Runtime.EverythingEngine.EnsureStarted();

        // 索引开关是独立提权调用，不启动界面、不占用单实例。
        if (args.Length >= 2 && string.Equals(args[0], "--set-index", StringComparison.Ordinal))
        {
            if (!IndexServiceManager.IsAdministrator())
            {
                return 1;
            }

            var enable = string.Equals(args[1], "on", StringComparison.OrdinalIgnoreCase);
            return new IndexServiceManager().SetIndex(enable) ? 0 : 1;
        }

        App.LaunchArgs = args;
        Application.Start(p =>
        {
            try
            {
                var queue = DispatcherQueue.GetForCurrentThread();
                SynchronizationContext.SetSynchronizationContext(
                    new DispatcherQueueSynchronizationContext(queue));
                new App();
            }
            catch (Exception ex)
            {
                CrashLog.Write(ex);
                throw;
            }
        });

        return 0;
    }
}
