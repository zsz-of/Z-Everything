namespace ZEverything.Models;

/// <summary>搜索请求：用户原文 + 由协议参数推导出的路径限定。</summary>
public sealed record SearchQuery(string Text, string? ScopePath, string DisplayName)
{
    public string ToEverythingQuery()
    {
        var text = Text.Trim();
        if (string.IsNullOrWhiteSpace(ScopePath))
        {
            return text;
        }

        var scope = $"path:\"{ScopePath.Trim()}\"";
        return string.IsNullOrEmpty(text) ? scope : $"{text} {scope}";
    }
}

public sealed record SearchResult(
    string Name,
    string FullPath,
    bool IsFolder,
    long Size,
    DateTime? Modified,
    DateTime? Created)
{
    public string SizeText => IsFolder ? "文件夹" : FormatSize(Size);

    public string ModifiedText => Modified?.ToString("yyyy-MM-dd HH:mm") ?? string.Empty;

    public string CreatedText => Created?.ToString("yyyy-MM-dd HH:mm") ?? string.Empty;

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.#} {units[unit]}";
    }
}

public enum IndexStartState
{
    Disabled,
    Manual,
    Automatic,
    DelayedAutomatic,
    Unknown
}

public enum ServiceRunState
{
    Running,
    Stopped,
    Unknown
}

public sealed record IndexStateSnapshot(
    IndexStartState StartState,
    ServiceRunState RunState)
{
    public bool IsFullyDisabled =>
        StartState == IndexStartState.Disabled && RunState == ServiceRunState.Stopped;
}

public sealed record RuntimeStatus(
    bool IsTakenOver,
    IndexStateSnapshot Index,
    bool EverythingAvailable,
    bool DatabaseLoaded,
    string Version,
    string Message);
