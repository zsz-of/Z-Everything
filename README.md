# Z-Everything

> Windows 桌面搜索路由程序：接管 `search:` / `search-ms:` 协议，把搜索请求交给 Everything 索引。

开发者：zsz　|　当前版本：v0.1.0（开发中）

## 许可证

本程序基于 **GNU General Public License v3.0 (GPLv3)** 开源协议发布。

Copyright (C) 2026 zsz

This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

本程序分发时附带希望其有用的保证，但不提供任何担保；甚至不提供适销性或特定用途适用性的默示担保。详见 [LICENSE](LICENSE)。

---

## 系统要求

- Windows 10 64 位及以上（目标框架 `net10.0-windows10.0.26100.0`）
- .NET 10 SDK；Windows App SDK 与 Windows SDK BuildTools 通过 NuGet 自动还原
- 程序目录 `engine/` 自带 Everything 1.5.0 便携版，无需另行安装 Everything

## 下载安装

- 仓库地址：https://github.com/zsz-of/Z-Everything
- 更新获取地址（GitHub Releases 最新发布接口）：https://api.github.com/repos/zsz-of/Z-Everything/releases/latest
- 发布包：https://github.com/zsz-of/Z-Everything/releases

当前为源码构建阶段，Release 尚未发布，请按“运行方式”从源码生成可执行程序。

## 项目简介

Z-Everything 接管系统默认的桌面搜索协议路由，把原本交给 Windows 索引的 `search:` / `search-ms:` 请求转到本程序，再通过 Everything SDK 查询索引，提供与 Everything 一致的高级搜索语法和即时结果。图标来自本机安装的 Everything 1.5.0，版权归 voidtools 所有；本项目不修改该图标。

入口文件：`Z-Everything/Program.cs`。核心目录：`Config/`、`Models/`、`Repos/`、`Services/`、`Runtime/`、`Views/`。

## 功能特性

| 功能 | 说明 | 依赖 |
|---|---|---|
| 搜索协议接管 | HKCU 级注册 `search:` / `search-ms:`，可完整还原 | Windows 注册表 |
| Everything 查询 | 支持 `ext:jpg`、`*.txt`、`path:`、正则等语法 | `Everything64.dll` |
| 托盘常驻 | 显示接管状态、Windows 索引状态、Everything 与数据库状态 | WinUI 3 |
| WSearch 开关 | 独立启用/禁用 Windows 索引，需 UAC 提权 | Windows 服务 |
| 互斥保护 | 接管开启时禁止启用 Windows 索引 | 内部状态机 |
| 单实例 | 新窗口请求转发到当前窗口 | 命名管道 |

## 目录结构

```
.
├── Z-Everything/          # WinUI 3 主程序源码
│   ├── Assets/            # 图标资源
│   ├── Config/            # 配置读写
│   ├── Models/            # 数据模型
│   ├── Repos/             # Everything SDK、协议注册、索引服务
│   ├── Runtime/           # 引擎启动、托盘、窗口辅助
│   ├── Services/          # URL 解析、单实例、接管服务
│   ├── Views/             # 状态窗、搜索窗、托盘菜单
│   ├── engine/            # Everything 便携版（构建时复制）
│   └── native/            # Everything64.dll
├── OleDbProvider/         # OLE DB 提供程序试验代码（未启用）
├── Verify/                # 非 GUI 验证程序
├── global.json
├── LICENSE
└── README.md
```

从源码恢复开发环境：安装 .NET 10 SDK，克隆本仓库后执行下方构建命令。

## 运行方式

```powershell
cd Worktree/v0.1.0/Z-Everything
dotnet build Z-Everything.csproj -c Release
dotnet publish Z-Everything.csproj -c Release -r win-x64 --self-contained false -o ..\..\..\Application\Windows
```

发布产物为 `Application\Windows\Z-Everything.exe`。在状态窗口点击「启用接管」后，系统发出的 `search:` / `search-ms:` 查询会转到本程序。配置保存在程序目录的 `z-everything_config.json`，删除后使用默认值。

非 GUI 验证：

```powershell
cd Worktree/v0.1.0/Verify
dotnet run -c Release -- --reg
```

`--reg` 会临时接管并还原搜索协议；其余检查均为只读或临时目录操作。

## 开源引用

| 项目 | 用途 | 仓库链接 |
|---|---|---|
| Everything (voidtools) | 索引引擎与 SDK | https://www.voidtools.com/ |
| Windows App SDK | WinUI 3 运行时 | https://github.com/microsoft/WindowsAppSDK |
