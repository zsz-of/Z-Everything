using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;
using ZEverything.Models;

namespace ZEverything.Repos;

/// <summary>读取与控制 Windows Search（WSearch）服务；修改时通过 UAC 单独提权。</summary>
public sealed class IndexServiceManager
{
    private const string ServiceName = "WSearch";
    private const string ServiceKeyPath = @"SYSTEM\CurrentControlSet\Services\WSearch";

    public static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public IndexStateSnapshot GetState()
    {
        var startState = ReadStartState();
        var runState = ReadRunState();
        return new IndexStateSnapshot(startState, runState);
    }

    public bool SetIndex(bool enable)
    {
        if (!IsAdministrator())
        {
            return ElevateAndSet(enable);
        }

        try
        {
            RunSc("config", ServiceName, $"start= {(enable ? "delayed-auto" : "disabled")}");
            RunSc(enable ? "start" : "stop", ServiceName);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static IndexStartState ReadStartState()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(ServiceKeyPath);
            if (key?.GetValue("Start") is not int start)
            {
                return IndexStartState.Unknown;
            }

            return start switch
            {
                4 => IndexStartState.Disabled,
                3 => IndexStartState.Manual,
                2 when key.GetValue("DelayedAutoStart") is int delayed && delayed == 1
                    => IndexStartState.DelayedAutomatic,
                2 => IndexStartState.Automatic,
                _ => IndexStartState.Unknown
            };
        }
        catch (Exception)
        {
            return IndexStartState.Unknown;
        }
    }

    private static ServiceRunState ReadRunState()
    {
        try
        {
            var output = RunSc("query", ServiceName);
            if (output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase))
            {
                return ServiceRunState.Running;
            }

            if (output.Contains("STOPPED", StringComparison.OrdinalIgnoreCase))
            {
                return ServiceRunState.Stopped;
            }

            return ServiceRunState.Unknown;
        }
        catch (Exception)
        {
            return ServiceRunState.Unknown;
        }
    }

    private bool ElevateAndSet(bool enable)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = Environment.ProcessPath ?? string.Empty,
                UseShellExecute = true,
                Verb = "runas",
                Arguments = $"--set-index {(enable ? "on" : "off")}"
            };

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return false;
            }

            process.WaitForExit(30000);
            return process.HasExited && process.ExitCode == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string RunSc(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "sc.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            throw new InvalidOperationException("无法启动 sc.exe");
        }

        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(15000);
        return output;
    }
}
