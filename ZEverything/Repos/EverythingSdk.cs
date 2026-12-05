using System.Runtime.InteropServices;
using ZEverything.Models;

namespace ZEverything.Repos;

/// <summary>Everything SDK（Everything64.dll）的最小 P/Invoke 封装。</summary>
public sealed class EverythingSdk
{
    private const string DllName = "Everything64.dll";

    private const uint RequestFileName = 0x00000001;
    private const uint RequestPath = 0x00000002;
    private const uint RequestFullPathAndFileName = 0x00000004;
    private const uint RequestSize = 0x00000010;
    private const uint RequestDateModified = 0x00000040;
    private const uint RequestDateCreated = 0x00000020;
    private const uint RequestAttributes = 0x00000100;

    private const uint RequestFlags = RequestFileName | RequestPath | RequestFullPathAndFileName |
                                      RequestSize | RequestDateModified | RequestDateCreated | RequestAttributes;

    private readonly object _gate = new();

    [DllImport(DllName, EntryPoint = "Everything_SetSearchW", CharSet = CharSet.Unicode)]
    private static extern void SetSearch([MarshalAs(UnmanagedType.LPWStr)] string query);

    [DllImport(DllName, EntryPoint = "Everything_SetRequestFlags")]
    private static extern void SetRequestFlags(uint flags);

    [DllImport(DllName, EntryPoint = "Everything_SetMax")]
    private static extern void SetMax(uint max);

    [DllImport(DllName, EntryPoint = "Everything_SetRegex")]
    private static extern void SetRegexNative([MarshalAs(UnmanagedType.Bool)] bool enable);

    [DllImport(DllName, EntryPoint = "Everything_SetMatchCase")]
    private static extern void SetMatchCaseNative([MarshalAs(UnmanagedType.Bool)] bool enable);

    [DllImport(DllName, EntryPoint = "Everything_SetMatchPath")]
    private static extern void SetMatchPathNative([MarshalAs(UnmanagedType.Bool)] bool enable);

    [DllImport(DllName, EntryPoint = "Everything_SetMatchWholeWord")]
    private static extern void SetMatchWholeWordNative([MarshalAs(UnmanagedType.Bool)] bool enable);

    [DllImport(DllName, EntryPoint = "Everything_QueryW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryNative([MarshalAs(UnmanagedType.Bool)] bool wait);

    [DllImport(DllName, EntryPoint = "Everything_GetNumResults")]
    private static extern uint GetNumResults();

    [DllImport(DllName, EntryPoint = "Everything_GetResultFullPathNameW", CharSet = CharSet.Unicode)]
    private static extern uint GetResultFullPathName(
        uint index,
        [Out] char[] buffer,
        uint bufferSizeInChars);

    [DllImport(DllName, EntryPoint = "Everything_IsFileResult")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsFileResult(uint index);

    [DllImport(DllName, EntryPoint = "Everything_IsFolderResult")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsFolderResult(uint index);

    [DllImport(DllName, EntryPoint = "Everything_GetResultSize")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetResultSize(uint index, out long size);

    [DllImport(DllName, EntryPoint = "Everything_GetResultDateModified")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetResultDateModified(uint index, out long fileTime);

    [DllImport(DllName, EntryPoint = "Everything_GetResultDateCreated")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetResultDateCreated(uint index, out long fileTime);

    [DllImport(DllName, EntryPoint = "Everything_GetLastError")]
    private static extern uint GetLastError();

    [DllImport(DllName, EntryPoint = "Everything_IsDBLoaded")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsDbLoaded();

    [DllImport(DllName, EntryPoint = "Everything_Reset")]
    private static extern void Reset();

    [DllImport(DllName, EntryPoint = "Everything_GetMajorVersion")]
    private static extern uint GetMajorVersion();

    [DllImport(DllName, EntryPoint = "Everything_GetMinorVersion")]
    private static extern uint GetMinorVersion();

    [DllImport(DllName, EntryPoint = "Everything_GetBuildNumber")]
    private static extern uint GetBuildNumber();

    public bool IsAvailable
    {
        get
        {
            try
            {
                return GetMajorVersion() > 0;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }
    }

    public bool DatabaseLoaded
    {
        get
        {
            try
            {
                lock (_gate)
                {
                    return IsDbLoaded();
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public string Version
    {
        get
        {
            try
            {
                return $"{GetMajorVersion()}.{GetMinorVersion()}.{GetBuildNumber()}";
            }
            catch (DllNotFoundException)
            {
                return "未安装";
            }
        }
    }

    /// <summary>同步查询 Everything；查询串原样交给 Everything，由其解析高级语法。</summary>
    public IReadOnlyList<SearchResult> Query(
        string query,
        int maxResults,
        bool matchCase = false,
        bool matchPath = false,
        bool wholeWord = false,
        bool regex = false)
    {
        try
        {
            return QueryCore(query, maxResults, matchCase, matchPath, wholeWord, regex);
        }
        catch (Exception)
        {
            return Array.Empty<SearchResult>();
        }
    }

    private IReadOnlyList<SearchResult> QueryCore(
        string query,
        int maxResults,
        bool matchCase,
        bool matchPath,
        bool wholeWord,
        bool regex)
    {
        lock (_gate)
        {
            Reset();
            SetMatchCaseNative(matchCase);
            SetMatchPathNative(matchPath);
            SetMatchWholeWordNative(wholeWord);
            SetRegexNative(regex);
            SetRequestFlags(RequestFlags);
            SetMax(maxResults <= 0 ? uint.MaxValue : (uint)maxResults);
            SetSearch(query);

            if (!QueryNative(wait: true))
            {
                return Array.Empty<SearchResult>();
            }

            var error = GetLastError();
            if (error != 0)
            {
                return Array.Empty<SearchResult>();
            }

            var count = (int)GetNumResults();
            var results = new List<SearchResult>(count);
            var buffer = new char[1024];

            for (uint i = 0; i < count; i++)
            {
                var length = GetResultFullPathName(i, buffer, (uint)buffer.Length);
                var fullPath = length > 0 ? new string(buffer, 0, (int)Math.Min(length, (uint)buffer.Length)) : string.Empty;
                if (string.IsNullOrEmpty(fullPath))
                {
                    continue;
                }

                var isFolder = IsFolderResult(i);
                long size = 0;
                if (!isFolder && GetResultSize(i, out var queriedSize))
                {
                    size = queriedSize;
                }

                DateTime? modified = null;
                if (GetResultDateModified(i, out var fileTime) && fileTime != 0)
                {
                    modified = DateTime.FromFileTimeUtc(fileTime).ToLocalTime();
                }

                DateTime? created = null;
                if (GetResultDateCreated(i, out var createdTime) && createdTime != 0)
                {
                    created = DateTime.FromFileTimeUtc(createdTime).ToLocalTime();
                }

                results.Add(new SearchResult(
                    Path.GetFileName(fullPath),
                    fullPath,
                    isFolder,
                    size,
                    modified,
                    created));
            }

            return results;
        }
    }
}
