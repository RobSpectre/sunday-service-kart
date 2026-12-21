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
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Sunday Service Kart.lnk'
$data = Join-Path $base 'SundayServiceKart_Data\StreamingAssets'
function Assert-KartInstallation([string]$ExpectedVersion) {
    if ((Get-Content "$base\version.txt") -ne $ExpectedVersion -or (Get-ItemProperty $key).DisplayVersion -ne $ExpectedVersion) {
        throw "Expected installed version $ExpectedVersion in version.txt and registry"
    }
    foreach ($name in 'SundayServiceKart.exe', 'UnityPlayer.dll', 'Uninstall.exe', 'credits.txt') {
        if (!(Test-Path (Join-Path $base $name))) { throw "Missing $name" }
    }
    $expanded = [version]$ExpectedVersion -ge [version]'0.10.0'
    $cosmo = [version]$ExpectedVersion -ge [version]'0.11.0'
    $tokyo = [version]$ExpectedVersion -ge [version]'0.12.0'
    $lastCourse = if ($tokyo) { 19 } elseif ($cosmo) { 18 } elseif ($expanded) { 14 } else { 11 }
    foreach ($course in 0..$lastCourse) {
        if (!(Test-Path "$data\KartArt\solids$course.json") -or !(Test-Path "$data\Routes\$course.json")) {
            throw "Missing course $course"
        }
        if ($expanded -and !(Test-Path "$data\KartArt\course$course.kart")) { throw "Missing scenery for course $course" }
    }
    if ($expanded) {
        $lastVehicle = if ([version]$ExpectedVersion -gt [version]'0.15.0') { 24 } elseif ($tokyo) { 21 } elseif ($cosmo) { 19 } else { 15 }
        foreach ($vehicle in 0..$lastVehicle) {
            if (!(Test-Path "$data\KartArt\vehicle$vehicle.kart")) { throw "Missing vehicle $vehicle" }
        }
    }
    if ($cosmo) {
        foreach ($item in 0..22) {
            if (!(Test-Path "$data\KartArt\item$item.kart")) { throw "Missing item $item" }
        }
    }
    if (!(Test-Path $shortcut)) { throw 'No Start menu shortcut' }
    if ([version]$ExpectedVersion -ge [version]'0.8.4') {
        if (!(Test-Path $launcher)) { throw 'Missing Windows launcher' }
        $shell = New-Object -ComObject WScript.Shell
        foreach ($link in $shortcut, $desktop) {
            if (!(Test-Path $link) -or $shell.CreateShortcut($link).TargetPath -ne $launcher) {
                throw "Invalid launcher shortcut $link"
            }
        }
    }
    if ((Get-Content "$base\user-note.txt") -ne 'keep') { throw 'Upgrade removed user data' }
    Write-Output "Verified installed files and shortcuts for $ExpectedVersion"
}
function Assert-KartStartup([string]$Link, [string]$ExpectedMessage, [string]$Run) {
    # Use the installed shortcut target and the normal startup path. Only Unity
    # gets extra arguments so the hosted runner does not need a display.
    $entry = (New-Object -ComObject WScript.Shell).CreateShortcut($Link)
    if ($entry.TargetPath -ne $launcher -or $entry.Arguments) { throw "Unexpected shortcut configuration $Link" }
    $playerLog = Join-Path $env:RUNNER_TEMP "kart-$Run.log"
    $arguments = '-batchmode -nographics --skip-intro -logFile "' + $playerLog + '"'
    $process = Start-Process -FilePath $entry.TargetPath -WorkingDirectory $base -ArgumentList $arguments -PassThru
    try {
        $deadline = (Get-Date).AddMinutes(3)
        do {
            Start-Sleep -Milliseconds 500
            if (Test-Path $playerLog) {
                $boot = Select-String -Path $playerLog -SimpleMatch "Sunday Service Kart v$Version"
                if ($boot) { break }
            }
        } while (!$process.HasExited -and (Get-Date) -lt $deadline)
        $log = Get-Content "$env:LOCALAPPDATA\Sunday Service Kart\launcher.log" -Raw
        Write-Output $log
        if ($log -notlike "*$ExpectedMessage*") { throw "Startup update failed, expected $ExpectedMessage" }
        if (!$boot) { throw "Unity did not start version $Version on $Run launch" }
        Write-Output "Unity startup confirmed on $Run launch at $Version"
        Assert-KartInstallation $Version
    } finally {
        # The launcher waits for its child. Close only the disposable player.
        Get-Process -Name SundayServiceKart -ErrorAction SilentlyContinue |
            Where-Object { $_.Path -eq "$base\SundayServiceKart.exe" } | Stop-Process
        if (!$process.WaitForExit(15000)) { throw 'Launcher still running after the test' }
    }
}
$checkUpdate = $env:STARTUP_UPDATE -eq 'true'
if ($checkUpdate) {
    if ([version]$Version -lt [version]'0.10.0') { throw 'Disable startup updates for versions before 0.10.0' }
    $oldSetup = (Resolve-Path 'previous\Sunday-Service-Kart-Setup.exe').Path
    $priorSetup = (Resolve-Path 'prior084\Sunday-Service-Kart-Setup.exe').Path
    if ((Get-FileHash $oldSetup).Hash -ne '171f3762c3a0d8d57b9e4fd5116cd71604559087ff3435216586c63b75303b09') {
        throw 'Unexpected 0.7.0 installer'
    }
    if ((Get-FileHash $priorSetup).Hash -ne 'ec8db0980ccc63adfbc40970e9711bd3451f36232c7e10d480cdb1a32e5106a2') {
        throw 'Unexpected 0.8.4 installer'
    }
    Invoke-KartSetup $oldSetup
    if ((Get-Content "$base\version.txt") -ne '0.7.0' -or (Test-Path $launcher)) { throw 'Expected legacy client' }
    Set-Content -Path "$base\user-note.txt" -Value 'keep'
    Invoke-KartSetup $priorSetup
    Assert-KartInstallation '0.8.4'
    Assert-KartStartup $shortcut "Updating v0.8.4-desktop to v${Version}-desktop" 'first'
    Assert-KartStartup $desktop "v${Version}-desktop is current" 'second'
    if (Test-Path "$base\SundayServiceKartLauncher.previous.exe") { throw 'Old launcher still present' }
} else {
    Invoke-KartSetup $Setup
    Set-Content -Path "$base\user-note.txt" -Value 'keep'
    Assert-KartInstallation $Version
}
Invoke-KartSetup $Setup
Assert-KartInstallation $Version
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
