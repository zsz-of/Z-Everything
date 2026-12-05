# ZEverything

> 本项目采用 GPLv3-or-later 协议，详见 [LICENSE](LICENSE)。

ZEverything 是一个 Windows 桌面搜索路由程序：它接管系统的 `search:` / `search-ms:` 搜索协议，把原本交给 Windows 索引的搜索请求转给自己，再通过 [Everything](https://www.voidtools.com/) SDK 查询，提供与 Everything 一致的高级搜索语法和即时结果。

图标来自本机安装的 Everything 1.5.0，版权归 voidtools 所有；本项目不修改该图标。

## 功能

- 接管 / 取消接管 `search:` 与 `search-ms:` 协议（HKCU 级注册，可完整还原）。
- 使用 Everything SDK 查询，完整支持 Everything 搜索语法（`ext:jpg`、`*.txt`、`path:`、正则等）。
- 托盘常驻，点击可查看运行状态：接管状态、Windows 索引状态、Everything 状态、数据库状态。
- 独立的「启用 / 禁用 Windows 索引（WSearch）」开关（需 UAC 提权）。
- 互斥保护：接管开启时不得启用 Windows 索引；开启接管前必须确认 WSearch 已禁用并停止。

## 内置引擎

程序目录 `engine/` 内含 Everything 1.5.0 便携版及语言文件，由 ZEverything 启动时以后台方式拉起，数据库与配置写在程序目录 `data/`。用户不需要另外安装 Everything；移除 `engine/` 后 SDK 查询会失败。



需要 .NET 10 SDK 和 Windows 10 SDK（Windows App SDK 通过 NuGet 自动还原）。不需要 WinApp CLI。

```powershell
cd Worktree/v0.1.0/ZEverything
dotnet build ZEverything.csproj -c Release
dotnet publish ZEverything.csproj -c Release -r win-x64 --self-contained false -o ..\..\..\Application\Windows
```

## 运行

运行 `Application\Windows\ZEverything.exe`。程序默认显示运行状态窗口并驻留托盘。

- 在状态窗口点击「启用接管」后，系统发出的 `search:` / `search-ms:` 查询会转到本程序。
- 配置保存在程序目录的 `zeverything_config.json`，删除后使用默认值。

## 验证

```powershell
cd Worktree/v0.1.0/Verify
dotnet run -c Release -- --reg
```

`--reg` 会临时接管并还原搜索协议；其余检查均为只读或临时目录操作。
