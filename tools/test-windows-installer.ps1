# Smoke test only on a disposable GitHub-hosted Windows runner.
param([Parameter(Mandatory)][string]$Setup, [Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'
$base = Join-Path $env:LOCALAPPDATA 'Programs\Sunday Service Kart'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\SundayServiceKart'
if ($env:CHECK_HOST -ne 'github-hosted' -or (Test-Path $base) -or (Test-Path $key)) {
    throw 'An isolated runner without an existing installation is required'
}
function Invoke-KartSetup([string]$File) {
    $process = Start-Process -FilePath $File -ArgumentList '/S' -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Installer exited with $($process.ExitCode)" }
}
Invoke-KartSetup $Setup
$data = Join-Path $base 'SundayServiceKart_Data\StreamingAssets'
foreach ($name in 'SundayServiceKart.exe', 'UnityPlayer.dll', 'Uninstall.exe', 'credits.txt') {
    if (!(Test-Path (Join-Path $base $name))) { throw "Missing $name" }
}
foreach ($course in 0..11) {
    if (!(Test-Path "$data\KartArt\solids$course.json") -or !(Test-Path "$data\Routes\$course.json")) {
        throw "Missing course $course"
    }
}
if ((Get-Content "$base\version.txt") -ne $Version -or (Get-ItemProperty $key).DisplayVersion -ne $Version) {
    throw 'Unexpected installed version'
}
$programs = [Environment]::GetFolderPath('Programs')
$shortcut = Join-Path $programs 'Sunday Service Kart.lnk'
if (!(Test-Path $shortcut)) { throw 'No Start menu shortcut' }
Set-Content -Path "$base\user-note.txt" -Value 'keep'
Invoke-KartSetup $Setup
Invoke-KartSetup "$base\Uninstall.exe"
foreach ($iteration in 1..30) {
    if (!(Test-Path "$base\Uninstall.exe")) { break }
    Start-Sleep -Seconds 1
}
if ((Test-Path $key) -or (Test-Path $shortcut) -or (Test-Path "$base\SundayServiceKart.exe") -or
    (Test-Path "$base\Uninstall.exe") -or (Test-Path $data)) {
    throw 'Uninstall left installed files, shortcuts or registry entries'
}
if ((Get-Content "$base\user-note.txt") -ne 'keep') { throw 'Uninstall removed an unrelated file' }
Write-Output "Passed install, reinstall and removal of $Version"
