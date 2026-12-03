# Batch Unity for the steps in Bridge\batch.txt (like run_photobatch.ps1, BelowNormal priority) with a memory guard: stops
# Unity if its working set passes -MaxWsGB (10) or its committed memory -MaxPrivGB (12), and logs the peak every 30 s to
# Logs\memguard.log. Why (3 Dec 2026): a whole-map light bake ran Unity to 36 GB on the 16 GB PC - Unity crashed, the GPU
# driver reset and the owner's Wi-Fi and editor hung. Use it for anything heavy (bakes, Build World):
#   powershell -NoProfile -ExecutionPolicy Bypass -File Tools\pipeline\run_photobatch_guarded.ps1 -MaxMinutes 40 -MaxWsGB 12 -MaxPrivGB 14
# (Build World peaks near 5 GB working set / 5.3 GB committed; a one-piece probe bake near 5.6 / 10.3.)
param([int]$MaxMinutes = 90, [double]$MaxWsGB = 10, [double]$MaxPrivGB = 12)
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$log = Join-Path $root 'Logs\photobatch.log'
$mem = Join-Path $root 'Logs\memguard.log'
New-Item -ItemType Directory -Force (Join-Path $root 'Logs') | Out-Null
Remove-Item $log -ErrorAction SilentlyContinue
Remove-Item Env:ELECTRON_RUN_AS_NODE -ErrorAction SilentlyContinue
"start $(Get-Date -Format HH:mm:ss) limits ws ${MaxWsGB}GB priv ${MaxPrivGB}GB" | Out-File $mem -Encoding utf8
$exe = 'C:\Program Files\Unity\Hub\Editor\6000.4.1f1\Editor\Unity.exe'
if (-not (Test-Path $exe)) { $exe = 'D:\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe' }   # the second PC has 6000.3.28 only (3 Dec 2026)
$cmd = '"' + $exe + '" -batchmode -quit -projectPath "' + $root + '" -executeMethod Nainital.EditorTools.PhotoBatch.Run -logFile "' + $log + '"'
$r = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{CommandLine = $cmd; CurrentDirectory = $root}
$id = $r.ProcessId
Start-Sleep 3
try { (Get-Process -Id $id).PriorityClass = 'BelowNormal' } catch {}
$t0 = Get-Date
$peakWs = 0; $peakPriv = 0; $lastLog = Get-Date
$stopped = $false
while ($true) {
    $p = Get-Process -Id $id -ErrorAction SilentlyContinue
    if (-not $p) { break }
    $ws = $p.WorkingSet64 / 1GB; $pv = $p.PrivateMemorySize64 / 1GB
    if ($ws -gt $peakWs) { $peakWs = $ws }
    if ($pv -gt $peakPriv) { $peakPriv = $pv }
    if ($ws -gt $MaxWsGB -or $pv -gt $MaxPrivGB) {
        "MEMORY LIMIT at $(Get-Date -Format HH:mm:ss): ws {0:N1} GB, priv {1:N1} GB - stopping Unity" -f $ws, $pv | Tee-Object -FilePath $mem -Append
        Stop-Process -Id $id -Force; $stopped = $true; break
    }
    if (((Get-Date) - $lastLog).TotalSeconds -ge 30) {
        "{0} ws {1:N1} GB priv {2:N1} GB (peak {3:N1} / {4:N1})" -f (Get-Date -Format HH:mm:ss), $ws, $pv, $peakWs, $peakPriv | Out-File $mem -Append -Encoding utf8
        $lastLog = Get-Date
    }
    if (((Get-Date) - $t0).TotalMinutes -gt $MaxMinutes) { "TIMEOUT - stopping"; Stop-Process -Id $id -Force; $stopped = $true; break }
    Start-Sleep 2
}
"unity exited after {0:N1} min; peak ws {1:N1} GB, peak priv {2:N1} GB{3}" -f ((Get-Date) - $t0).TotalMinutes, $peakWs, $peakPriv, $(if ($stopped) { " (STOPPED)" } else { "" })
if (Test-Path $log) {
    Select-String -Path $log -Pattern '\[Batch\]|\[Nainital\] (GI|eatery|eateries)|WORLD BUILT|error CS|Exception:|crash has been intercepted' |
        ForEach-Object { $_.Line.Substring(0, [Math]::Min(240, $_.Line.Length)) }
}
