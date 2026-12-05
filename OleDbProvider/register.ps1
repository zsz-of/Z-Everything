param([switch]$Restore)

$ErrorActionPreference = 'Stop'
$targetClsid = '{9E175B8B-F52A-11D8-B9A5-505054503030}'
$classes = 'Registry::HKEY_CURRENT_USER\Software\Classes'
$assemblyName = 'ZEverything.OleDb, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
$dll = 'D:\Code\Program\Z-Everything\Application\Windows\ZEverything.OleDb.dll'

$components = @(
    @{ Clsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90}'; Class = 'ZEverything.OleDb.ZEverythingDataSource' },
    @{ Clsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F91}'; Class = 'ZEverything.OleDb.ZEverythingSession' },
    @{ Clsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F92}'; Class = 'ZEverything.OleDb.ZEverythingCommand' },
    @{ Clsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F93}'; Class = 'ZEverything.OleDb.ZEverythingRowset' },
    @{ Clsid = $targetClsid; Class = 'ZEverything.OleDb.ZEverythingDataSource' }
)

function New-ComServer($clsid, $className) {
    $key = "$classes\CLSID\$clsid"
    New-Item -Path "$key\InprocServer32\0.0.0.0" -Force | Out-Null
    Set-ItemProperty -LiteralPath "$key\InprocServer32" -Name '(default)' -Value 'mscoree.dll'
    Set-ItemProperty -LiteralPath "$key\InprocServer32" -Name 'ThreadingModel' -Value 'Both'
    foreach ($path in @("$key\InprocServer32", "$key\InprocServer32\0.0.0.0")) {
        Set-ItemProperty -LiteralPath $path -Name 'Class' -Value $className
        Set-ItemProperty -LiteralPath $path -Name 'Assembly' -Value $assemblyName
        Set-ItemProperty -LiteralPath $path -Name 'RuntimeVersion' -Value 'v4.0.30319'
        Set-ItemProperty -LiteralPath $path -Name 'CodeBase' -Value ("file:///" + ($dll -replace '\\','/'))
    }
    Set-ItemProperty -LiteralPath $key -Name '(default)' -Value $className
    New-Item -Path "$key\Implemented Categories\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}" -Force | Out-Null
    Set-ItemProperty -LiteralPath $key -Name 'ProgId' -Value $className
}

if ($Restore) {
    foreach ($component in $components) {
        $key = "$classes\CLSID\$($component.Clsid)"
        if (Test-Path -LiteralPath $key) { Remove-Item -LiteralPath $key -Recurse -Force }
    }
    Write-Output 'RESTORED: HKCU class overrides removed.'
    return
}

if (-not (Test-Path -LiteralPath $dll)) { throw "Missing $dll" }
foreach ($component in $components) {
    New-ComServer $component.Clsid $component.Class
}
Write-Output 'INSTALLED: HKCU class overrides for Search.CollatorDSO.'
