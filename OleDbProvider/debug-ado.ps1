$ErrorActionPreference = 'Stop'
$target = '{9E175B8B-F52A-11D8-B9A5-505054503030}'
$dataSource = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90}'
$dll = 'D:\Code\Program\Z-Everything\Application\Windows\ZEverything.OleDb.dll'
$trace = 'D:\Code\Program\Z-Everything\Worktree\v0.1.0\OleDbProvider\trace.log'
$assembly = 'ZEverything.OleDb, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
$key = "Registry::HKEY_CURRENT_USER\Software\Classes\CLSID\$target"
$script = 'D:\Code\Program\Z-Everything\Worktree\v0.1.0\OleDbProvider\test-ado.ps1'

function Set-OurInproc($clsid) {
    $p = "Registry::HKEY_CURRENT_USER\Software\Classes\CLSID\$clsid"
    New-Item -Path "$p\InprocServer32\0.0.0.0" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$p\InprocServer32" -Name '(default)' -Value 'mscoree.dll'
    Set-ItemProperty -LiteralPath "$p\InprocServer32" -Name 'ThreadingModel' -Value 'Both'
    foreach ($x in @("$p\InprocServer32", "$p\InprocServer32\0.0.0.0")) {
        Set-ItemProperty -LiteralPath $x -Name 'Class' -Value 'ZEverything.OleDb.ZEverythingDataSource'
        Set-ItemProperty -LiteralPath $x -Name 'Assembly' -Value $assembly
        Set-ItemProperty -LiteralPath $x -Name 'RuntimeVersion' -Value 'v4.0.30319'
        Set-ItemProperty -LiteralPath $x -Name 'CodeBase' -Value ("file:///" + ($dll -replace '\\','/'))
    }
    Set-ItemProperty -LiteralPath $p -Name '(default)' -Value 'Z-Everything OLE DB Provider'
}

$hadOverride = Test-Path -LiteralPath $key
if ($hadOverride) { throw 'Existing HKCU override detected; abort to avoid destroying user state.' }

try {
    Set-OurInproc $target
    Set-OurInproc $dataSource
    Remove-Item -LiteralPath $trace -Force -ErrorAction SilentlyContinue
    Write-Output '=== ADO TEST (temporary HKCU override) ==='
    & $script
    Write-Output '=== TRACE (last 120 lines) ==='
    if (Test-Path $trace) { Get-Content -LiteralPath $trace -Tail 120 } else { Write-Output '(no trace)' }
}
finally {
    foreach ($clsid in @($target, $dataSource)) {
        $p = "Registry::HKEY_CURRENT_USER\Software\Classes\CLSID\$clsid"
        if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Recurse -Force }
    }
    Write-Output '=== RESTORED: HKCU override removed ==='
    Write-Output "override exists=$(Test-Path -LiteralPath $key)"
}
