using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using ZEverything.Repos;

namespace ZEverything;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        global::WinRT.ComWrappersSupport.InitializeComWrappers();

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
            var queue = DispatcherQueue.GetForCurrentThread();
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(queue));
            new App();
        });

        return 0;
    }
}
