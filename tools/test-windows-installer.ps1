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
$launcher = Join-Path $base 'SundayServiceKartLauncher.exe'
$desktop = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Sunday Service Kart.lnk'
$checkUpdate = $env:STARTUP_UPDATE -eq 'true'
if ($checkUpdate) {
    $oldSetup = (Resolve-Path 'previous\Sunday-Service-Kart-Setup.exe').Path
    if ((Get-FileHash $oldSetup).Hash -ne '171f3762c3a0d8d57b9e4fd5116cd71604559087ff3435216586c63b75303b09') {
        throw 'Unexpected 0.7.0 installer'
    }
    Invoke-KartSetup $oldSetup
    if ((Get-Content "$base\version.txt") -ne '0.7.0' -or (Test-Path $launcher)) { throw 'Expected legacy client' }
    Set-Content -Path "$base\user-note.txt" -Value 'keep'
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
if ($checkUpdate) {
    if ((Get-Content "$base\user-note.txt") -ne 'keep') { throw 'Upgrade removed user data' }
    $shell = New-Object -ComObject WScript.Shell
    foreach ($link in $shortcut, $desktop) {
        if (!(Test-Path $link) -or $shell.CreateShortcut($link).TargetPath -ne $launcher) {
            throw "Invalid launcher shortcut $link"
        }
    }
    # Only the disposable version marker changes. Fetch the real signed Setup
    # once, then confirm a second launch sees the installed version as current.
    Set-Content "$base\version.txt" '0.7.0' -Encoding ascii
    foreach ($expected in 'Updating', 'is current') {
        $process = Start-Process -FilePath $launcher -WorkingDirectory $base -ArgumentList '--update-only' -Wait -PassThru
        $log = Get-Content "$env:LOCALAPPDATA\Sunday Service Kart\launcher.log" -Raw
        Write-Output $log
        if ($process.ExitCode -ne 0 -or $log -notmatch $expected -or (Get-Content "$base\version.txt") -ne $Version -or
            !(Test-Path $launcher) -or !(Test-Path "$base\SundayServiceKart.exe")) { throw 'Startup update failed' }
    }
    if (Test-Path "$base\SundayServiceKartLauncher.previous.exe") { throw 'Old launcher still present' }
} else {
    Set-Content -Path "$base\user-note.txt" -Value 'keep'
}
Invoke-KartSetup $Setup
Invoke-KartSetup "$base\Uninstall.exe"
foreach ($iteration in 1..30) {
    $left = @($key, $shortcut, $desktop, $launcher, "$base\SundayServiceKart.exe", "$base\Uninstall.exe", $data) |
        Where-Object { Test-Path $_ }
    if (!$left) { break }
    Start-Sleep -Seconds 1
}
if ($left) { throw "Uninstall left $left" }
if ((Get-Content "$base\user-note.txt") -ne 'keep') { throw 'Uninstall removed an unrelated file' }
Write-Output "Passed install, reinstall and removal of $Version"
