param([string]$Extra = '', [string]$Threading = 'Both')

$ErrorActionPreference = 'Stop'
$target = '{9E175B8B-F52A-11D8-B9A5-505054503030}'
$dataSource = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90}'
$dll = 'D:\Code\Program\Z-Everything\Application\Windows\ZEverything.OleDb.dll'
$trace = 'D:\Code\Program\Z-Everything\Worktree\v0.1.0\OleDbProvider\trace.log'
$assembly = 'ZEverything.OleDb, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
$targetKey = "Registry::HKEY_CURRENT_USER\Software\Classes\CLSID\$target"

function Set-OurInproc($clsid) {
    $p = "Registry::HKEY_CURRENT_USER\Software\Classes\CLSID\$clsid"
    New-Item -Path "$p\InprocServer32\0.0.0.0" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$p\InprocServer32" -Name '(default)' -Value 'mscoree.dll'
    Set-ItemProperty -LiteralPath "$p\InprocServer32" -Name 'ThreadingModel' -Value $Threading
    foreach ($x in @("$p\InprocServer32", "$p\InprocServer32\0.0.0.0")) {
        Set-ItemProperty -LiteralPath $x -Name 'Class' -Value 'ZEverything.OleDb.ZEverythingDataSource'
        Set-ItemProperty -LiteralPath $x -Name 'Assembly' -Value $assembly
        Set-ItemProperty -LiteralPath $x -Name 'RuntimeVersion' -Value 'v4.0.30319'
        Set-ItemProperty -LiteralPath $x -Name 'CodeBase' -Value ("file:///" + ($dll -replace '\\','/'))
    }
    Set-ItemProperty -LiteralPath $p -Name '(default)' -Value 'Windows Search Data Source'
    New-Item -Path "$p\OLE DB Provider" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$p\OLE DB Provider" -Name '(default)' -Value 'Z-Everything OLE DB Provider'
    New-Item -Path "$p\ProgID" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$p\ProgID" -Name '(default)' -Value 'Search.CollatorDSO.1'
    New-Item -Path "$p\VersionIndependentProgID" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$p\VersionIndependentProgID" -Name '(default)' -Value 'Search.CollatorDSO'
}

if (Test-Path -LiteralPath $targetKey) { throw 'Existing override; abort.' }

$child = @"
`$ErrorActionPreference='Continue'
`$conn = New-Object -ComObject ADODB.Connection
try {
  `$conn.Open('Provider=Search.CollatorDSO;Extended Properties="Application=Windows";$Extra')
  Write-Output ('OPEN_OK state=' + `$conn.State)
  `$rs = `$conn.Execute("SELECT TOP 5 System.ItemUrl FROM SystemIndex")
  `$n=0; while(-not `$rs.EOF -and `$n -lt 5){ Write-Output ('ROW ' + `$rs.Fields.Item(0).Value); `$rs.MoveNext(); `$n++ }
  Write-Output ('ROWS=' + `$n)
  `$conn.Close()
} catch { Write-Output ('FAIL: ' + `$_.Exception.Message) }
try {
  for(`$i=0; `$i -lt `$conn.Errors.Count; `$i++) {
    `$e = `$conn.Errors.Item(`$i)
    Write-Output ('ADOERR ' + `$i + ': num=0x' + `$e.Number.ToString('X8') + ' src=' + `$e.Source + ' desc=' + `$e.Description)
  }
} catch { Write-Output ('ERRDUMP FAILED: ' + `$_.Exception.Message) }
"@

try {
    Set-OurInproc $target
    Set-OurInproc $dataSource
    Remove-Item -LiteralPath $trace -Force -ErrorAction SilentlyContinue
    $temp = Join-Path $env:TEMP 'ze-ado-child.ps1'
    Set-Content -LiteralPath $temp -Value $child -Encoding UTF8
    Write-Output "=== Extra: '$Extra' ==="
    $p = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File', "`"$temp`"") -Wait -PassThru -NoNewWindow
    Write-Output "child exit=$($p.ExitCode)"
    Write-Output '--- trace tail ---'
    if (Test-Path $trace) { Get-Content -LiteralPath $trace -Tail 12 } else { Write-Output '(no trace)' }
}
finally {
    foreach ($clsid in @($target, $dataSource)) {
        $p2 = "Registry::HKEY_CURRENT_USER\Software\Classes\CLSID\$clsid"
        if (Test-Path -LiteralPath $p2) { Remove-Item -LiteralPath $p2 -Recurse -Force }
    }
    Write-Output "RESTORED: target=$(Test-Path -LiteralPath $targetKey)"
}
