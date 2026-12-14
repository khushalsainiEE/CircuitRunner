# Runs the automated smoke test on the Windows build and prints the results.
# First build it in Unity: menu Circuit Runner > Build Windows. Then right-click this file > Run with PowerShell.
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root "Builds\Windows\CircuitRunner.exe"
$log = Join-Path $PSScriptRoot "autotest_log.txt"
if (-not (Test-Path $exe)) { Write-Host "No build found. In Unity use Circuit Runner > Build Windows first."; Read-Host "Press Enter to close"; exit 1 }
$p = Start-Process $exe -ArgumentList "-batchmode", "-nographics", "-autotest", "-logFile", "`"$log`"" -PassThru -Wait
Select-String -Path $log -Pattern "\[AUTOTEST\]" | ForEach-Object { $_.Line }
if ($p.ExitCode -eq 0) { Write-Host "`nALL CHECKS PASSED" -ForegroundColor Green } else { Write-Host "`nSOME CHECKS FAILED (exit code $($p.ExitCode))" -ForegroundColor Red }
Read-Host "Press Enter to close"
