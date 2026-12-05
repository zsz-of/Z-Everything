param([string]$Query = "SELECT System.ItemNameDisplay, System.ItemUrl FROM SystemIndex WHERE CONTAINS(System.FileName,'test')")

$ErrorActionPreference = 'Continue'
$conn = New-Object -ComObject ADODB.Connection
$conn.ConnectionTimeout = 15
$conn.CommandTimeout = 30

Write-Output "=== OPEN ==="
try {
    $conn.Open('Provider=Search.CollatorDSO;Extended Properties="Application=Windows"')
    Write-Output "OPEN OK state=$($conn.State)"
} catch {
    Write-Output "OPEN FAILED: $($_.Exception.Message)"
}
Write-Output "--- Errors after open (count=$($conn.Errors.Count)) ---"
for ($i = 0; $i -lt $conn.Errors.Count; $i++) {
    $e = $conn.Errors.Item($i)
    Write-Output ("  [{0}] Number=0x{1:X8} ({1}) SQLState={2} NativeError={3} Source='{4}' Desc='{5}'" -f $i, $e.Number, $e.SQLState, $e.NativeError, $e.Source, $e.Description)
}
$conn.Errors.Clear()

if ($conn.State -eq 1) {
    Write-Output "=== EXECUTE ==="
    Write-Output "SQL: $Query"
    try {
        $rs = $conn.Execute($Query)
        Write-Output "EXECUTE OK"
        $fields = @()
        for ($f = 0; $f -lt $rs.Fields.Count; $f++) { $fields += $rs.Fields.Item($f).Name }
        Write-Output ("FIELDS ({0}): {1}" -f $fields.Count, ($fields -join ' | '))
        $n = 0
        while (-not $rs.EOF) {
            if ($n -lt 10) {
                $vals = @()
                for ($f = 0; $f -lt $rs.Fields.Count; $f++) { $vals += [string]$rs.Fields.Item($f).Value }
                Write-Output ("  ROW {0}: {1}" -f $n, ($vals -join ' | '))
            }
            $n++
            $rs.MoveNext()
        }
        $rs.Close()
        Write-Output "ROWS TOTAL: $n"
    } catch {
        Write-Output "EXECUTE FAILED: $($_.Exception.Message)"
    }
    Write-Output "--- Errors after execute (count=$($conn.Errors.Count)) ---"
    for ($i = 0; $i -lt $conn.Errors.Count; $i++) {
        $e = $conn.Errors.Item($i)
        Write-Output ("  [{0}] Number=0x{1:X8} ({1}) SQLState={2} NativeError={3} Source='{4}' Desc='{5}'" -f $i, $e.Number, $e.SQLState, $e.NativeError, $e.Source, $e.Description)
    }
    $conn.Close()
}
Write-Output "=== DONE ==="
