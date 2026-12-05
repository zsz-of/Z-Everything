using System.Web;
using ZEverything.Models;

namespace ZEverything.Services;

/// <summary>
/// 解析 search: / search-ms: 协议 URL。
/// Windows 只保证 query 与 crumb=location 被系统使用，其余 AQS 属性忽略。
/// </summary>
public static class SearchUrlParser
{
    public static SearchQuery Parse(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return new SearchQuery(string.Empty, null, "Z-Everything");
        }

        var colon = url.IndexOf(':');
        if (colon < 0)
        {
            return new SearchQuery(Decode(url), null, "Z-Everything");
        }

        var payload = url[(colon + 1)..].TrimStart('/');
        var parameters = ParseParameters(payload);

        var query = Decode(parameters.GetValueOrDefault("query", string.Empty));
        string? scope = null;
        string? displayName = null;

        foreach (var (key, value) in parameters)
        {
            if (!string.Equals(key, "crumb", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var decoded = Decode(value);
            if (TryExtractLocation(decoded, out var location))
            {
                scope = location;
            }
        }

        if (parameters.TryGetValue("displayname", out var name))
        {
            displayName = Decode(name);
        }

        return new SearchQuery(query, scope, string.IsNullOrWhiteSpace(displayName) ? "Z-Everything" : displayName!);
    }

    private static Dictionary<string, string> ParseParameters(string payload)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in payload.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = part.IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            var key = part[..equals].Trim();
            var value = part[(equals + 1)..];
            result.TryAdd(key, value);
        }

        return result;
    }

    private static bool TryExtractLocation(string crumb, out string? location)
    {
        location = null;
        foreach (var marker in new[] { "location:", "folder:", "store:" })
        {
            var index = crumb.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                continue;
            }

            var rest = crumb[(index + marker.Length)..];
            var comma = rest.IndexOf(',');
            if (comma >= 0)
            {
                rest = rest[..comma];
            }

            rest = rest.Trim().TrimEnd('\\');
            if (rest.Length > 0)
            {
                location = rest;
                return true;
            }
        }

        return false;
    }

    private static string Decode(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        try
        {
            return HttpUtility.UrlDecode(value);
        }
        catch (Exception)
        {
            return value;
        }
    }
}
