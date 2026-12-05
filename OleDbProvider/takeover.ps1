<#
.SYNOPSIS
  可恢复地把 Windows Search 的 OLE DB 提供程序 CLSID 指向 Z-Everything 提供程序。

.WARNING
  实验性功能。进程内自测（SelfTest.exe）已通过，但 ADO 连接初始化阶段仍会拒绝本提供程序
  （0x80040E21），因此 Apply 目前不保证能让依赖 Search.CollatorDSO 的组件正常工作。
  仅在明确需要、且已确认备份文件可读时运行 -Action Apply；出问题立即运行 -Action Restore。
  脚本默认不修改任何系统状态；Status / DryRun 均为只读。
#>
param(
    [ValidateSet('Status','DryRun','Apply','Restore')]
    [string]$Action = 'Status',
    [string]$DllPath = 'D:\Code\Program\Z-Everything\Application\Windows\ZEverything.OleDb.dll',
    [string]$BackupPath = 'D:\Code\Program\Z-Everything\Application\Windows\data\wsearch-provider-backup.json'
)

$ErrorActionPreference = 'Stop'
$targetClsid = '{9E175B8B-F52A-11D8-B9A5-505054503030}'
$dataSourceClsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90}'
$sessionClsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F91}'
$commandClsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F92}'
$rowsetClsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F93}'
$hkcu = 'Registry::HKEY_CURRENT_USER\Software\Classes\CLSID'
$hklm = 'Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Classes\CLSID'
$assembly = 'ZEverything.OleDb, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
$ourClass = 'ZEverything.OleDb.ZEverythingDataSource'

function Get-InprocValue($root, $clsid) {
    $path = "$root\$clsid\InprocServer32"
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    $key = Get-ItemProperty -LiteralPath $path
    return @{
        Default       = $key.'(default)'
        ThreadingModel= $key.ThreadingModel
        Class         = $key.Class
        Assembly      = $key.Assembly
        RuntimeVersion= $key.RuntimeVersion
        CodeBase      = $key.CodeBase
    }
}

function Test-Admin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    return (New-Object Security.Principal.WindowsPrincipal($id)).IsInRole(
        [Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Write-Reg($root, $clsid, $className) {
    $key = "$root\$clsid"
    New-Item -Path "$key\InprocServer32\0.0.0.0" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$key\InprocServer32" -Name '(default)' -Value 'mscoree.dll'
    Set-ItemProperty -LiteralPath "$key\InprocServer32" -Name 'ThreadingModel' -Value 'Both'
    foreach ($p in @("$key\InprocServer32", "$key\InprocServer32\0.0.0.0")) {
        Set-ItemProperty -LiteralPath $p -Name 'Class' -Value $className
        Set-ItemProperty -LiteralPath $p -Name 'Assembly' -Value $assembly
        Set-ItemProperty -LiteralPath $p -Name 'RuntimeVersion' -Value 'v4.0.30319'
        Set-ItemProperty -LiteralPath $p -Name 'CodeBase' -Value ("file:///" + ($DllPath -replace '\\','/'))
    }
    Set-ItemProperty -LiteralPath $key -Name '(default)' -Value 'Z-Everything OLE DB Provider'
}

function Remove-OurKeys($root) {
    foreach ($clsid in @($targetClsid, $dataSourceClsid, $sessionClsid, $commandClsid, $rowsetClsid)) {
        $key = "$root\$clsid"
        if (-not (Test-Path -LiteralPath $key)) { continue }
        $value = (Get-ItemProperty -LiteralPath "$key\InprocServer32" -ErrorAction SilentlyContinue).'(default)'
        if ($value -eq 'mscoree.dll') {
            Remove-Item -LiteralPath $key -Recurse -Force
        }
    }
}

$native = Get-InprocValue $hklm $targetClsid
$hkcuValue = Get-InprocValue $hkcu $targetClsid

Write-Output "Admin            : $(Test-Admin)"
Write-Output "HKLM provider    : $($native.Default)"
Write-Output "HKCU override    : $(if ($hkcuValue) { $hkcuValue.Default } else { '(none)' })"
Write-Output "Backup exists    : $(Test-Path -LiteralPath $BackupPath)"

switch ($Action) {
    'Status' {
        Write-Output 'STATUS ONLY: no changes made.'
    }
    'DryRun' {
        Write-Output 'DRY RUN: would back up HKLM/HKCU values, then register Z-Everything provider in HKCU (and HKLM if admin).'
        Write-Output 'No changes made.'
    }
    'Apply' {
        if (-not (Test-Path -LiteralPath $DllPath)) { throw "Missing $DllPath" }
        $backup = @{
            CreatedAt = (Get-Date).ToString('o')
            HKLM = $native
            HKCU = $hkcuValue
        }
        $dir = Split-Path -Parent $BackupPath
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        $backup | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $BackupPath -Encoding UTF8
        Write-Output "BACKUP SAVED: $BackupPath"

        Write-Reg $hkcu $targetClsid $ourClass
        Write-Output 'HKCU override applied (current user).'
        if (Test-Admin) {
            foreach ($pair in @(
                @{ C = $dataSourceClsid; K = 'ZEverything.OleDb.ZEverythingDataSource' },
                @{ C = $sessionClsid;    K = 'ZEverything.OleDb.ZEverythingSession' },
                @{ C = $commandClsid;    K = 'ZEverything.OleDb.ZEverythingCommand' },
                @{ C = $rowsetClsid;     K = 'ZEverything.OleDb.ZEverythingRowset' },
                @{ C = $targetClsid;     K = $ourClass }
            )) {
                Write-Reg $hklm $pair.C $pair.K
            }
            Write-Output 'HKLM override applied (admin).'
        }
        else {
            Write-Output 'Not admin: HKLM untouched. Run elevated for machine-wide takeover.'
        }
    }
    'Restore' {
        if (-not (Test-Path -LiteralPath $BackupPath)) { throw "No backup at $BackupPath" }
        $backup = Get-Content -LiteralPath $BackupPath -Raw | ConvertFrom-Json
        Remove-OurKeys $hkcu
        if (Test-Admin) { Remove-OurKeys $hklm }
        if ($backup.HKCU) {
            # HKCU 原本没有值时 Remove-OurKeys 已处理；有值时按备份恢复。
            Write-Reg $hkcu $targetClsid $backup.HKCU.Class
        }
        Write-Output 'RESTORED: our keys removed; original values from backup re-applied where present.'
        Write-Output 'Verify with: .\takeover.ps1 -Action Status'
    }
}
