using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ZEverything.Models;

namespace ZEverything.Views;

/// <summary>
/// 搜索窗口的“高级命令”实现：文件操作、撤销、书签、配置导入导出及帮助类对话框。
/// 与 SearchWindow.xaml.cs 同属一个 partial class，因此可直接访问其私有字段。
/// </summary>
public sealed partial class SearchWindow
{
    // 一条可撤销操作：Kind = "rename" 或 "delete"。
    private sealed record UndoRecord(
        string Kind,
        string OriginalPath,
        string CurrentPath,
        bool IsFolder,
        string Description);

    // 进程内撤销栈（静态，跨窗口实例保留）。
    private static readonly Stack<UndoRecord> UndoStack = new();

    // 项目仓库地址与更新获取地址（GitHub Releases 最新发布接口）。
    private const string RepositoryUrl = "https://github.com/zsz-of/Z-Everything";
    private const string UpdateUrl = "https://api.github.com/repos/zsz-of/Z-Everything/releases/latest";

    internal void HandleAdvancedCommand(string tag, string label)
    {
        switch (tag)
        {
            case "cmd.newWindow":
                StatusText.Text = "Z-Everything 为单实例程序：新窗口请求已在当前窗口处理，请使用本窗口搜索。";
                break;
            case "cmd.newTab":
                SearchBox.Text = string.Empty;
                _filter = string.Empty;
                if (ResultsList.SelectedItem is not null)
                {
                    ResultsList.SelectedItem = null;
                }

                StatusText.Text = "已重置搜索（新标签模拟）：输入关键词开始新的查询。";
                break;
            case "cmd.undo":
                UndoLast();
                break;
            case "cmd.rename":
                RenameSelected();
                break;
            case "cmd.delete":
                DeleteSelected();
                break;
            case "cmd.folders":
                ShowInfo("文件夹侧栏",
                    "Z-Everything 直接使用 Everything 建立的 NTFS 索引，不维护独立的文件夹树侧栏。\n" +
                    "可以按 Ctrl+F 或在不破坏索引的前提下，使用 SearchBox 中的 path: 语法限定目录，例如：\n" +
                    "    path:\"D:\\Projects\"  *.cs\n" +
                    "文件夹浏览与索引配置均由 Everything 自身提供。");
                break;
            case "cmd.preview":
                ShowItemInfo(preview: true);
                break;
            case "cmd.details":
                ShowItemInfo(preview: false);
                break;
            case "cmd.help":
                ShowHelp();
                break;
            case "cmd.about":
                ShowAbout();
                break;
            case "cmd.manageBookmarks":
                ManageBookmarks();
                break;
            case "cmd.importExport":
                ExportConfig();
                break;
            case "cmd.journal":
                ShowInfo("索引日志",
                    "索引日志由 Everything 服务自身记录与维护。\n" +
                    "Z-Everything 仅通过 Everything64.dll 查询索引，不会读取、清空或篡改 Everything 的日志。\n" +
                    "如需查看日志，请在 Everything 主程序中打开“工具 → 索引日志”。");
                break;
            case "cmd.rebuild":
                ShowInfo("强制重建索引",
                    "强制重建索引属于高风险操作，必须由 Everything 自身执行。\n" +
                    "Z-Everything 不会自动重建索引，以免打断当前查询或丢失索引状态。\n" +
                    "如需重建，请在 Everything 主程序中选择“工具 → 强制重建”。");
                break;
            default:
                StatusText.Text = $"未知命令：{tag}（{label}）";
                break;
        }
    }

    // ------------------------------------------------------------------
    // 通用对话框辅助
    // ------------------------------------------------------------------

    private void ShowInfo(string title, string message)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = "关闭"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        _ = dialog.ShowAsync();
    }

    private void ShowItemInfo(bool preview)
    {
        if (ResultsList.SelectedItem is not SearchResult selected)
        {
            ShowInfo(preview ? "预览窗格" : "详细信息",
                preview
                    ? "请先在结果列表中选择一个项目，再打开预览。"
                    : $"当前查询：{SearchBox.Text}\n结果数量：{_allResults.Count}\n排序依据：{_sortKey}\n" +
                      "提示：列表中的名称、路径、大小、修改日期、创建日期列即为详细信息视图。");
            return;
        }

        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new TextBlock
        {
            Text = selected.Name,
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(new TextBlock { Text = $"类型：{(selected.IsFolder ? "文件夹" : "文件")}" });
        panel.Children.Add(new TextBlock
        {
            Text = $"完整路径：{selected.FullPath}",
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(new TextBlock { Text = $"大小：{selected.SizeText}" });
        panel.Children.Add(new TextBlock
        {
            Text = $"修改日期：{(string.IsNullOrEmpty(selected.ModifiedText) ? "—" : selected.ModifiedText)}"
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"创建日期：{(string.IsNullOrEmpty(selected.CreatedText) ? "—" : selected.CreatedText)}"
        });

        var dialog = new ContentDialog
        {
            Title = preview ? "预览" : "详细信息",
            Content = panel,
            CloseButtonText = "关闭"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        _ = dialog.ShowAsync();
    }

    private void ShowHelp()
    {
        ShowInfo("帮助",
            "常用快捷键：\n" +
            "  Ctrl+N 新建窗口（单实例）  Ctrl+T 重置搜索  Ctrl+Q 退出\n" +
            "  Ctrl+S 导出结果 CSV        Ctrl+D 添加书签\n" +
            "  Ctrl+Z 撤销                F2 重命名\n" +
            "  Ctrl+I 区分大小写          Ctrl+U 匹配路径\n" +
            "  Ctrl+B 全字匹配            Ctrl+R 正则表达式\n" +
            "  Alt+P 预览                 Ctrl+Shift+6 详细信息\n" +
            "  Ctrl+P 选项                F1 帮助  Ctrl+F1 关于\n\n" +
            "搜索语法与 Everything 完全兼容，例如：\n" +
            "  *.cs  path:\"D:\\Src\"  ext:jpg;png  dm:2026-01-01");
    }

    private void ShowAbout()
    {
        var version = typeof(SearchWindow).Assembly.GetName().Version?.ToString() ?? "未知版本";
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(new TextBlock
        {
            Text = $"Z-Everything {version}\n\n" +
                   "基于 Everything 索引的 WinUI 3 搜索前端。\n" +
                   $"Everything SDK：{(_sdk.IsAvailable ? _sdk.Version : "未安装/未运行")}\n" +
                   "运行模式：单实例，配置存放于程序自身目录。",
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new HyperlinkButton
        {
            Content = $"仓库地址：{RepositoryUrl}",
            NavigateUri = new Uri(RepositoryUrl)
        });
        content.Children.Add(new HyperlinkButton
        {
            Content = $"更新获取地址：{UpdateUrl}",
            NavigateUri = new Uri(UpdateUrl)
        });

        var dialog = new ContentDialog
        {
            Title = "关于 Z-Everything",
            Content = content,
            CloseButtonText = "关闭"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        _ = dialog.ShowAsync();
    }

    // ------------------------------------------------------------------
    // 撤销：重命名 / 删除到回收站
    // ------------------------------------------------------------------

    private void UndoLast()
    {
        if (UndoStack.Count == 0)
        {
            StatusText.Text = "没有可撤销的操作。";
            return;
        }

        var record = UndoStack.Peek();
        var detail = record.Kind == "rename"
            ? $"将“{record.OriginalPath}”重新命名为“{record.CurrentPath}”。再次撤销会把文件改回原名。"
            : $"将“{record.OriginalPath}”删除到回收站。撤销会尝试从回收站还原该文件。";

        var dialog = new ContentDialog
        {
            Title = "撤销",
            Content = new TextBlock
            {
                Text = $"确定要撤销以下操作吗？\n\n{record.Description}\n{detail}",
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = "撤销",
            CloseButtonText = "取消"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        dialog.PrimaryButtonClick += (_, _) => ApplyUndo(record);
        _ = dialog.ShowAsync();
    }

    private void ApplyUndo(UndoRecord record)
    {
        UndoStack.Pop();

        if (record.Kind == "rename")
        {
            try
            {
                if (!File.Exists(record.CurrentPath) && !Directory.Exists(record.CurrentPath))
                {
                    StatusText.Text = $"撤销失败：找不到“{record.CurrentPath}”。";
                    return;
                }

                if (File.Exists(record.OriginalPath) || Directory.Exists(record.OriginalPath))
                {
                    StatusText.Text = $"撤销失败：原路径“{record.OriginalPath}”已被占用。";
                    return;
                }

                if (record.IsFolder)
                {
                    Directory.Move(record.CurrentPath, record.OriginalPath);
                }
                else
                {
                    File.Move(record.CurrentPath, record.OriginalPath);
                }

                RestoreResultName(record.CurrentPath, record.OriginalPath);
                StatusText.Text = $"已撤销重命名：{Path.GetFileName(record.OriginalPath)}";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"撤销重命名失败：{ex.Message}";
            }

            return;
        }

        // 删除操作的撤销：从回收站还原原始文件。
        if (TryRestoreFromRecycleBin(record.OriginalPath, out var message))
        {
            ReinsertResult(record.OriginalPath, record.IsFolder);
        }

        StatusText.Text = message;
    }

    private void RestoreResultName(string oldPath, string newPath)
    {
        for (var i = 0; i < _results.Count; i++)
        {
            if (string.Equals(_results[i].FullPath, oldPath, StringComparison.OrdinalIgnoreCase))
            {
                _results[i] = _results[i] with
                {
                    Name = Path.GetFileName(newPath),
                    FullPath = newPath
                };
            }
        }

        for (var i = 0; i < _allResults.Count; i++)
        {
            if (string.Equals(_allResults[i].FullPath, oldPath, StringComparison.OrdinalIgnoreCase))
            {
                _allResults[i] = _allResults[i] with
                {
                    Name = Path.GetFileName(newPath),
                    FullPath = newPath
                };
            }
        }
    }

    private void RemoveResult(string path)
    {
        for (var i = _results.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_results[i].FullPath, path, StringComparison.OrdinalIgnoreCase))
            {
                _results.RemoveAt(i);
            }
        }

        _allResults.RemoveAll(r => string.Equals(r.FullPath, path, StringComparison.OrdinalIgnoreCase));
    }

    private void ReinsertResult(string path, bool isFolder)
    {
        if (_allResults.Any(r => string.Equals(r.FullPath, path, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        long size = 0;
        DateTime? modified = null;
        DateTime? created = null;
        try
        {
            if (isFolder)
            {
                var di = new DirectoryInfo(path);
                modified = di.LastWriteTime;
                created = di.CreationTime;
            }
            else if (File.Exists(path))
            {
                var fi = new FileInfo(path);
                size = fi.Length;
                modified = fi.LastWriteTime;
                created = fi.CreationTime;
            }
        }
        catch (Exception)
        {
            // 读取元数据失败时保留基础信息即可。
        }

        var restored = new SearchResult(Path.GetFileName(path), path, isFolder, size, modified, created);
        _allResults.Insert(0, restored);
        _results.Insert(0, restored);
    }

    // 通过回收站的 $I 元数据文件找到原路径匹配的 $R 实体并移回原位。
    private static bool TryRestoreFromRecycleBin(string originalPath, out string message)
    {
        try
        {
            var sid = WindowsIdentity.GetCurrent().User?.Value;
            if (string.IsNullOrEmpty(sid))
            {
                message = "无法取得当前用户 SID；请在回收站中手动还原。";
                return false;
            }

            foreach (var drive in Environment.GetLogicalDrives())
            {
                var folder = Path.Combine(drive, "$Recycle.Bin", sid);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (var meta in Directory.EnumerateFiles(folder, "$I*"))
                {
                    try
                    {
                        var bytes = File.ReadAllBytes(meta);
                        if (bytes.Length < 28)
                        {
                            continue;
                        }

                        var header = BitConverter.ToInt64(bytes, 0);
                        var offset = header == 2 ? 28 : 24;
                        var charCount = header == 2
                            ? BitConverter.ToInt32(bytes, 24)
                            : (bytes.Length - offset) / 2;
                        if (charCount <= 0)
                        {
                            continue;
                        }

                        var byteCount = Math.Min(charCount * 2, bytes.Length - offset);
                        var stored = Encoding.Unicode.GetString(bytes, offset, byteCount).TrimEnd('\0');
                        if (!string.Equals(stored, originalPath, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var fileName = Path.GetFileName(meta);
                        if (fileName.Length <= 2)
                        {
                            continue;
                        }

                        var dataPath = Path.Combine(folder, "$R" + fileName.Substring(2));
                        if (!File.Exists(dataPath) && !Directory.Exists(dataPath))
                        {
                            continue;
                        }

                        var parent = Path.GetDirectoryName(originalPath);
                        if (!string.IsNullOrEmpty(parent))
                        {
                            Directory.CreateDirectory(parent);
                        }

                        if (Directory.Exists(dataPath))
                        {
                            Directory.Move(dataPath, originalPath);
                        }
                        else
                        {
                            File.Move(dataPath, originalPath);
                        }

                        message = $"已从回收站还原：{originalPath}";
                        return true;
                    }
                    catch (Exception)
                    {
                        // 单条元数据损坏时继续查找下一条。
                    }
                }
            }

            message = $"未能自动还原“{originalPath}”；请在回收站中手动恢复。";
            return false;
        }
        catch (Exception ex)
        {
            message = $"还原失败：{ex.Message}；请在回收站中手动恢复。";
            return false;
        }
    }

    // ------------------------------------------------------------------
    // 重命名
    // ------------------------------------------------------------------

    private void RenameSelected()
    {
        if (ResultsList.SelectedItem is not SearchResult selected)
        {
            StatusText.Text = "请先选择一个要重命名的项目。";
            return;
        }

        if (!File.Exists(selected.FullPath) && !Directory.Exists(selected.FullPath))
        {
            StatusText.Text = "该项目已不存在，无法重命名。";
            return;
        }

        var nameBox = new TextBox
        {
            Header = "新名称",
            Text = selected.Name
        };
        var dialog = new ContentDialog
        {
            Title = "重命名",
            Content = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock
                    {
                        Text = $"原路径：{selected.FullPath}",
                        TextWrapping = TextWrapping.Wrap
                    },
                    nameBox
                }
            },
            PrimaryButtonText = "重命名",
            CloseButtonText = "取消"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        dialog.PrimaryButtonClick += (_, _) => ApplyRename(selected, nameBox.Text);
        _ = dialog.ShowAsync();
    }

    private void ApplyRename(SearchResult selected, string newNameInput)
    {
        var newName = newNameInput.Trim();
        if (string.IsNullOrEmpty(newName))
        {
            StatusText.Text = "重命名失败：名称不能为空。";
            return;
        }

        if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || newName.Contains('\\') || newName.Contains('/'))
        {
            StatusText.Text = "重命名失败：名称包含非法字符。";
            return;
        }

        if (string.Equals(newName, selected.Name, StringComparison.OrdinalIgnoreCase))
        {
            StatusText.Text = "名称未改变。";
            return;
        }

        var parent = Path.GetDirectoryName(selected.FullPath);
        if (string.IsNullOrEmpty(parent))
        {
            StatusText.Text = "重命名失败：无法确定所在目录。";
            return;
        }

        var target = Path.Combine(parent, newName);
        if (File.Exists(target) || Directory.Exists(target))
        {
            StatusText.Text = $"重命名失败：目标“{target}”已存在。";
            return;
        }

        try
        {
            if (selected.IsFolder)
            {
                Directory.Move(selected.FullPath, target);
            }
            else
            {
                File.Move(selected.FullPath, target);
            }

            UndoStack.Push(new UndoRecord(
                "rename",
                selected.FullPath,
                target,
                selected.IsFolder,
                $"重命名 {selected.Name}"));

            RestoreResultName(selected.FullPath, target);
            StatusText.Text = $"已将“{selected.Name}”重命名为“{newName}”。";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"重命名失败：{ex.Message}";
        }
    }

    // ------------------------------------------------------------------
    // 删除到回收站
    // ------------------------------------------------------------------

    private void DeleteSelected()
    {
        if (ResultsList.SelectedItem is not SearchResult selected)
        {
            StatusText.Text = "请先选择一个要删除的项目。";
            return;
        }

        if (!File.Exists(selected.FullPath) && !Directory.Exists(selected.FullPath))
        {
            StatusText.Text = "该项目已不存在，无法删除。";
            return;
        }

        var dialog = new ContentDialog
        {
            Title = "删除到回收站",
            Content = new TextBlock
            {
                Text = $"确定要将以下项目删除到回收站吗？\n\n{selected.FullPath}\n\n" +
                       "项目可从回收站恢复；此操作可通过“撤销”尝试自动还原。",
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = "删除到回收站",
            CloseButtonText = "取消"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        dialog.PrimaryButtonClick += (_, _) => ApplyDelete(selected);
        _ = dialog.ShowAsync();
    }

    private void ApplyDelete(SearchResult selected)
    {
        var code = DeleteToRecycleBin(selected.FullPath);
        if (code != 0)
        {
            StatusText.Text = $"删除失败：SHFileOperation 返回 {code}。";
            return;
        }

        UndoStack.Push(new UndoRecord(
            "delete",
            selected.FullPath,
            string.Empty,
            selected.IsFolder,
            $"删除 {selected.Name} 到回收站"));

        RemoveResult(selected.FullPath);
        StatusText.Text = $"已将“{selected.Name}”删除到回收站。";
    }

    private const uint FoDelete = 0x0003;
    private const ushort FofAllowUndo = 0x0040;
    private const ushort FofNoConfirmation = 0x0010;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileOpStructW
    {
        public IntPtr hwnd;
        public uint wFunc;
        [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
        [MarshalAs(UnmanagedType.LPWStr)] public string pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        [MarshalAs(UnmanagedType.LPWStr)] public string lpszProgressTitle;
    }

    [DllImport("shell32.dll", EntryPoint = "SHFileOperationW", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref ShFileOpStructW lpFileOp);

    private int DeleteToRecycleBin(string path)
    {
        try
        {
            var op = new ShFileOpStructW
            {
                hwnd = Win32Interop.GetWindowFromWindowId(AppWindow.Id),
                wFunc = FoDelete,
                pFrom = path + "\0", // SHFileOperation 要求双 0 结尾
                pTo = string.Empty,
                fFlags = (ushort)(FofAllowUndo | FofNoConfirmation)
            };
            return SHFileOperation(ref op);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"删除调用失败：{ex.Message}";
            return -1;
        }
    }

    // ------------------------------------------------------------------
    // 书签管理
    // ------------------------------------------------------------------

    private void ManageBookmarks()
    {
        var config = _configStore.Load();
        var listText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var input = new TextBox
        {
            Header = "新书签（搜索串）",
            Text = SearchBox.Text.Trim()
        };

        void Refresh()
        {
            listText.Text = config.Bookmarks.Count == 0
                ? "（暂无书签）"
                : string.Join("\n", config.Bookmarks.Select((b, i) => $"{i + 1}. {b}"));
        }

        Refresh();

        var addButton = new Button { Content = "添加" };
        addButton.Click += (_, _) =>
        {
            var value = input.Text.Trim();
            if (value.Length == 0)
            {
                StatusText.Text = "书签内容不能为空。";
                return;
            }

            if (config.Bookmarks.Any(b => string.Equals(b, value, StringComparison.Ordinal)))
            {
                StatusText.Text = "该书签已存在。";
                return;
            }

            config.Bookmarks.Add(value);
            _configStore.Save(config);
            Refresh();
            StatusText.Text = $"已添加书签，共 {config.Bookmarks.Count} 个。";
        };

        var clearButton = new Button { Content = "清空" };
        clearButton.Click += (_, _) =>
        {
            config.Bookmarks.Clear();
            _configStore.Save(config);
            Refresh();
            StatusText.Text = "已清空全部书签。";
        };

        var panel = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                listText,
                input,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children = { addButton, clearButton }
                }
            }
        };

        var dialog = new ContentDialog
        {
            Title = "管理书签",
            Content = panel,
            CloseButtonText = "关闭"
        };
        dialog.XamlRoot = ResultsList.XamlRoot;
        _ = dialog.ShowAsync();
    }

    // ------------------------------------------------------------------
    // 配置导入 / 导出
    // ------------------------------------------------------------------

    private void ExportConfig()
    {
        try
        {
            var source = _configStore.Path;
            if (!File.Exists(source))
            {
                _configStore.Save(_configStore.Load());
            }

            var destination = Path.Combine(AppContext.BaseDirectory, "z-everything_config.export.json");
            File.Copy(source, destination, overwrite: true);
            StatusText.Text = $"配置已导出到 {destination}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"配置导出失败：{ex.Message}";
        }
    }
}
