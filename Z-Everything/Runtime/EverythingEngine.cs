using System.Diagnostics;

namespace ZEverything.Runtime;

/// <summary>随程序附带 Everything 引擎，启动时在后台拉起，不依赖用户另外安装 Everything。</summary>
public static class EverythingEngine
{
    public static void EnsureStarted()
    {
        var engineDir = Path.Combine(AppContext.BaseDirectory, "engine");
        var exe = Path.Combine(engineDir, "Everything.exe");
        if (!File.Exists(exe))
        {
            return;
        }

        var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(dataDir);

        var database = Path.Combine(dataDir, "Everything.db");
        var config = Path.Combine(dataDir, "Everything.ini");
        var startInfo = new ProcessStartInfo(exe)
        {
            Arguments = $"-startup -db \"{database}\" -config \"{config}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = engineDir
        };

        try
        {
            Process.Start(startInfo);
        }
        catch (Exception)
        {
            // 引擎已在运行或无法启动时，SDK 查询仍会给出明确提示。
        }
    }
}
