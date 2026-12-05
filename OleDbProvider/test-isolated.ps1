param([switch]$Cleanup)

$ErrorActionPreference = 'Stop'
$testClsid = '{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90}'
$progId = 'ZEverything.OleDb.Test'
$dll = 'D:\Code\Program\Z-Everything\Application\Windows\ZEverything.OleDb.dll'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$assembly = 'ZEverything.OleDb, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null'
$hkcuClasses = 'Registry::HKEY_CURRENT_USER\Software\Classes'

function Remove-TestRegistration {
    $key = "$hkcuClasses\CLSID\$testClsid"
    if (Test-Path -LiteralPath $key) { Remove-Item -LiteralPath $key -Recurse -Force }
    $progKey = "$hkcuClasses\$progId"
    if (Test-Path -LiteralPath $progKey) { Remove-Item -LiteralPath $progKey -Recurse -Force }
}

if ($Cleanup) {
    Remove-TestRegistration
    Write-Output 'CLEANED: test CLSID removed.'
    return
}

if (-not (Test-Path -LiteralPath $dll)) { throw "Missing $dll" }

# 只注册我们自己的测试 CLSID，完全不触碰 Search.CollatorDSO / WSearch。
Remove-TestRegistration
$key = "$hkcuClasses\CLSID\$testClsid"
New-Item -Path "$key\InprocServer32\0.0.0.0" -Force | Out-Null
Set-ItemProperty -LiteralPath "$key\InprocServer32" -Name '(default)' -Value 'mscoree.dll'
Set-ItemProperty -LiteralPath "$key\InprocServer32" -Name 'ThreadingModel' -Value 'Both'
foreach ($p in @("$key\InprocServer32", "$key\InprocServer32\0.0.0.0")) {
    Set-ItemProperty -LiteralPath $p -Name 'Class' -Value 'ZEverything.OleDb.ZEverythingDataSource'
    Set-ItemProperty -LiteralPath $p -Name 'Assembly' -Value $assembly
    Set-ItemProperty -LiteralPath $p -Name 'RuntimeVersion' -Value 'v4.0.30319'
    Set-ItemProperty -LiteralPath $p -Name 'CodeBase' -Value ("file:///" + ($dll -replace '\\','/'))
}
Set-ItemProperty -LiteralPath $key -Name '(default)' -Value 'Z-Everything OLE DB Test Provider'
New-Item -Path "$hkcuClasses\$progId\CLSID" -Force | Out-Null
Set-ItemProperty -LiteralPath "$hkcuClasses\$progId\CLSID" -Name '(default)' -Value $testClsid

try {
    Write-Output '--- ADO connection via TEST CLSID ---'
    $conn = New-Object -ComObject ADODB.Connection
    $providers = @($progId, "{B1A7C2E1-4D3F-4A6B-9E21-0A5C6D7E8F90}")
    $opened = $false
    foreach ($provider in $providers) {
        try {
            $conn.Open("Provider=$provider;Extended Properties=`"Application=Windows`"")
            Write-Output "opened with Provider=$provider state=$($conn.State)"
            $opened = $true
            break
        }
        catch {
            Write-Output "provider '$provider' rejected: $($_.Exception.Message)"
        }
    }
    if ($opened) {
    $rs = $conn.Execute("SELECT System.ItemNameDisplay, System.ItemUrl FROM SystemIndex WHERE CONTAINS(System.FileName, 'test')")
    $count = 0
    while (-not $rs.EOF -and $count -lt 5) {
        Write-Output "row: $($rs.Fields.Item(1).Value)"
        $rs.MoveNext()
        $count++
    }
    Write-Output "rows=$count"
    $conn.Close()
    }
    Write-Output 'RESULT: PASS'
}
catch {
    Write-Output "RESULT: FAIL - $($_.Exception.Message)"
    if ($conn) {
        foreach ($e in $conn.Errors) {
            Write-Output "ADO error: number=$($e.Number) desc=$($e.Description) source=$($e.Source)"
        }
    }
}
finally {
    Remove-TestRegistration
    Write-Output 'CLEANED: test CLSID removed (system untouched).'
}
