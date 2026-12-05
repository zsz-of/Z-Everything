using Microsoft.Win32;

namespace ZEverything.Repos;

/// <summary>
/// 接管 search: / search-ms: 协议。只在 HKCU 下写入，且记录原值以便完整还原。
/// </summary>
public sealed class SearchProtocolStore
{
    private static readonly string[] Schemes = { "search", "search-ms" };

    private sealed record ValueBackup(
        string Scheme,
        string SubPath,
        string Name,
        object? Value,
        RegistryValueKind Kind,
        bool ValueExisted,
        bool KeyExisted);

    private readonly string _exePath;
    private readonly object _gate = new();
    private List<ValueBackup>? _backup;

    public SearchProtocolStore(string exePath)
    {
        _exePath = exePath;
    }

    public bool IsTakenOver()
    {
        foreach (var scheme in Schemes)
        {
            var command = ReadCommand(scheme);
            if (command is null || !command.Contains("--search-url", StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    public void TakeOver()
    {
        lock (_gate)
        {
            _backup = CaptureBackup();
            foreach (var scheme in Schemes)
            {
                WriteScheme(scheme);
            }
        }

        NotifyShell();
    }

    public void Restore()
    {
        lock (_gate)
        {
            if (_backup is not null)
            {
                ApplyBackup(_backup);
                _backup = null;
            }
            else
            {
                // 进程重启后没有内存备份：只移除本程序写入的键。
                foreach (var scheme in Schemes)
                {
                    var command = ReadCommand(scheme);
                    if (command is not null && command.Contains("--search-url", StringComparison.Ordinal))
                    {
                        using var root = Registry.CurrentUser.OpenSubKey(@"Software\Classes", writable: true);
                        root?.DeleteSubKeyTree(scheme, throwOnMissingSubKey: false);
                    }
                }
            }
        }

        NotifyShell();
    }

    private static List<ValueBackup> CaptureBackup()
    {
        var backup = new List<ValueBackup>();
        foreach (var scheme in Schemes)
        {
            CaptureValue(backup, scheme, string.Empty, string.Empty);
            CaptureValue(backup, scheme, string.Empty, "URL Protocol");
            CaptureValue(backup, scheme, "DefaultIcon", string.Empty);
            CaptureValue(backup, scheme, @"shell\open\command", string.Empty);
        }

        return backup;
    }

    private static void CaptureValue(List<ValueBackup> backup, string scheme, string subPath, string name)
    {
        var fullPath = string.IsNullOrEmpty(subPath)
            ? $@"Software\Classes\{scheme}"
            : $@"Software\Classes\{scheme}\{subPath}";

        using var key = Registry.CurrentUser.OpenSubKey(fullPath);
        if (key is null)
        {
            backup.Add(new ValueBackup(scheme, subPath, name, null, RegistryValueKind.None, false, false));
            return;
        }

        var names = key.GetValueNames();
        var existed = names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
        backup.Add(new ValueBackup(
            scheme,
            subPath,
            name,
            existed ? key.GetValue(name) : null,
            existed ? key.GetValueKind(name) : RegistryValueKind.None,
            existed,
            true));
    }

    private static void ApplyBackup(IEnumerable<ValueBackup> backup)
    {
        var entries = backup.ToList();

        // 原本不存在的子键：整棵删掉，确保还原后无残留。
        foreach (var group in entries.GroupBy(b => (b.Scheme, b.SubPath)))
        {
            if (group.First().KeyExisted)
            {
                continue;
            }

            DeleteKey(group.Key.Scheme, group.Key.SubPath);
        }

        foreach (var entry in entries.Where(e => e.KeyExisted))
        {
            ApplyValue(entry);
        }
    }

    private static void DeleteKey(string scheme, string subPath)
    {
        if (string.IsNullOrEmpty(subPath))
        {
            using var root = Registry.CurrentUser.OpenSubKey(@"Software\Classes", writable: true);
            root?.DeleteSubKeyTree(scheme, throwOnMissingSubKey: false);
            return;
        }

        var lastSlash = subPath.LastIndexOf('\\');
        var parentPath = lastSlash < 0 ? string.Empty : subPath[..lastSlash];
        var name = lastSlash < 0 ? subPath : subPath[(lastSlash + 1)..];
        var parentFullPath = string.IsNullOrEmpty(parentPath)
            ? $@"Software\Classes\{scheme}"
            : $@"Software\Classes\{scheme}\{parentPath}";

        using var parent = Registry.CurrentUser.OpenSubKey(parentFullPath, writable: true);
        parent?.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
    }

    private static void ApplyValue(ValueBackup entry)
    {
        var fullPath = string.IsNullOrEmpty(entry.SubPath)
            ? $@"Software\Classes\{entry.Scheme}"
            : $@"Software\Classes\{entry.Scheme}\{entry.SubPath}";

        if (!entry.ValueExisted)
        {
            using var existing = Registry.CurrentUser.OpenSubKey(fullPath, writable: true);
            existing?.DeleteValue(entry.Name, throwOnMissingValue: false);
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey(fullPath);
        key.SetValue(entry.Name, entry.Value!, entry.Kind);
    }

    private string? ReadCommand(string scheme)
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{scheme}\shell\open\command");
        return key?.GetValue(string.Empty) as string;
    }

    private void WriteScheme(string scheme)
    {
        using var root = Registry.CurrentUser.CreateSubKey(@"Software\Classes");

        using var schemeKey = root.CreateSubKey(scheme);
        schemeKey.SetValue(string.Empty, "Z-Everything Search Protocol", RegistryValueKind.String);
        schemeKey.SetValue("URL Protocol", string.Empty, RegistryValueKind.String);

        using var iconKey = schemeKey.CreateSubKey("DefaultIcon");
        iconKey.SetValue(string.Empty, $"\"{_exePath}\",0", RegistryValueKind.String);

        using var commandKey = schemeKey.CreateSubKey(@"shell\open\command");
        commandKey.SetValue(string.Empty, $"\"{_exePath}\" --search-url \"%1\"", RegistryValueKind.String);
    }

    private static void NotifyShell()
    {
        NativeMethods.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
    }

    private static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("shell32.dll")]
        internal static extern void SHChangeNotify(
            int eventId,
            uint flags,
            IntPtr item1,
            IntPtr item2);
    }
}
