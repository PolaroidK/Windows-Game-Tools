$ErrorActionPreference = 'Stop'
# Dieser Ablauf deinstalliert Testinstallationen und darf nie im echten Profil laufen.
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Die Installer-Lebenszyklusprüfung ist ausschließlich auf einem isolierten GitHub-Runner erlaubt.'
}
$repositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
[xml]$product=Get-Content -LiteralPath (Join-Path $repositoryRoot 'project/aoe-iv/AoE4-Cheat-Tasten/AoE4-Cheat-Tasten.csproj') -Raw
$version=[string]$product.Project.PropertyGroup.Version
$setupPath = Join-Path $repositoryRoot 'build\aoe-iv\delivery\AoE4-Cheats-Setup.exe'
$installPath = Join-Path $env:ProgramFiles 'AoE4-Cheats'
$appPath = Join-Path $installPath 'AoE4-Cheats.exe'
$profilePath = Join-Path $env:LOCALAPPDATA 'AoE4-Cheats'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$shortcutPath = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'AoE4-Cheats.lnk'
$testOutput = Join-Path $repositoryRoot 'build\aoe-iv\InstallerTests'
if ((Test-Path -LiteralPath $installPath) -or (Test-Path -LiteralPath $profilePath) -or
    (Get-ItemProperty -LiteralPath $runKey -Name 'AoE4-Cheats' -ErrorAction SilentlyContinue)) {
    throw 'Der Runner enthält schon eine Installation oder ein Profil. Prüfung zum Schutz vorhandener Daten abgebrochen.'
}
New-Item -ItemType Directory -Path $testOutput -Force | Out-Null
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class InstallerTestWindowMessages {
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr window, out Rect rectangle);
    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int metric);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public MouseInput Mouse; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public Rect Bounds, WorkArea; public uint Flags; }
    public static Rect WorkArea(IntPtr window) {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromWindow(window, 2), ref info)) throw new InvalidOperationException("Monitorfläche fehlt.");
        return info.WorkArea;
    }
    public static void ClickCaption(IntPtr window, int indexFromRight) {
        if (!GetWindowRect(window, out var bounds)) throw new InvalidOperationException("Fenstergröße fehlt.");
        var scale = GetDpiForWindow(window) / 96.0;
        var point = new Point { X = bounds.Right - (int)((24 + 46 * indexFromRight) * scale), Y = bounds.Top + (int)(21 * scale) };
        var target = WindowFromPoint(point);
        if (target == IntPtr.Zero || target == window || GetAncestor(target, 2) != window)
            throw new InvalidOperationException("Der installierte Fensterknopf wird von der Maus nicht erreicht.");
        var width = GetSystemMetrics(78);
        var height = GetSystemMetrics(79);
        if (width <= 1 || height <= 1) throw new InvalidOperationException("Der isolierte Runner besitzt keine nutzbare Desktopfläche.");
        var inputs = new[] {
            new Input { Mouse = new MouseInput {
                X = (int)Math.Round((point.X - GetSystemMetrics(76)) * 65535.0 / (width - 1)),
                Y = (int)Math.Round((point.Y - GetSystemMetrics(77)) * 65535.0 / (height - 1)),
                Flags = 0xc001 } }, // Absolute Mausbewegung auf dem virtuellen Desktop.
            new Input { Mouse = new MouseInput { Flags = 0x0002 } }, // Linke Taste drücken.
            new Input { Mouse = new MouseInput { Flags = 0x0004 } }  // Linke Taste loslassen.
        };
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)
            throw new InvalidOperationException("Der isolierte Runner konnte den vollständigen Mausklick nicht senden.");
    }
}
'@

function Invoke-CheckedProcess([string]$Executable, [string[]]$Arguments) {
    # Inno kann Unterprozesse für Installation und Selbstlöschung verwenden.
    # -Wait wartet den Prozessbaum ab; Process.WaitForExit nur den ersten Prozess.
    $process = Start-Process -FilePath $Executable -ArgumentList $Arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Installer-Prozess fehlgeschlagen: $($process.ExitCode)" }
}
function Install-TestSetup([string]$Name, [string[]]$ExtraArguments = @()) {
    Write-Output "Installer-Prüfung: $Name"
    Invoke-CheckedProcess $setupPath (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/SP-', '/NORESTART',
        ('/LOG="' + (Join-Path $testOutput ($Name + '.log')) + '"')) + $ExtraArguments)
    if (-not (Test-Path -LiteralPath $appPath) -or -not (Test-Path -LiteralPath $shortcutPath)) { throw 'Installation oder Startmenü-Verknüpfung fehlt.' }
    $actualFiles = @(Get-ChildItem -LiteralPath $installPath -Recurse -File | ForEach-Object { [IO.Path]::GetRelativePath($installPath, $_.FullName) })
    $uninstallEntry = Get-ItemProperty -LiteralPath 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{2E39461D-80B5-4C67-9A93-0CC9009E4F3B}_is1'
    $script:uninstallerPath = $uninstallEntry.UninstallString.Trim('"')
    if ([IO.Path]::GetDirectoryName($script:uninstallerPath) -ne $installPath -or
        [IO.Path]::GetFileName($script:uninstallerPath) -notmatch '^unins[0-9]{3}\.exe$') { throw 'Deinstallation verweist außerhalb des Testpakets.' }
    $uninstallName = [IO.Path]::GetFileNameWithoutExtension($script:uninstallerPath)
    $expectedFiles = @('AoE4-Cheats.exe', 'README.md', 'Assets\App.png', ($uninstallName + '.exe'), ($uninstallName + '.dat'))
    if (Compare-Object $actualFiles $expectedFiles) { throw ('Unerwarteter Paketinhalt bei ' + $Name + ': ' + ($actualFiles -join ', ')) }
    if ((Get-Item -LiteralPath $appPath).VersionInfo.ProductVersion -ne $version) { throw 'Installierte Produktversion ist falsch.' }
    $shell = New-Object -ComObject WScript.Shell
    if ($shell.CreateShortcut($shortcutPath).Arguments -ne '--show') { throw 'Startmenü öffnet das Fenster nicht ausdrücklich.' }
}
function Assert-Autostart([bool]$Expected) {
    $entry = (Get-ItemProperty -LiteralPath $runKey -Name 'AoE4-Cheats' -ErrorAction SilentlyContinue).'AoE4-Cheats'
    if ($Expected -and $entry -ne ('"' + $appPath + '" --minimized')) { throw 'Autostart ist nicht korrekt im Tray eingerichtet.' }
    if (-not $Expected -and $entry) { throw 'Ein abgewählter Autostart wurde wieder aktiviert.' }
}
function Uninstall-TestSetup([string]$Name) {
    Write-Output "Installer-Prüfung: $Name"
    Invoke-CheckedProcess $script:uninstallerPath @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART',
        ('/LOG="' + (Join-Path $testOutput ($Name + '.log')) + '"'))
    if ((Test-Path -LiteralPath $appPath) -or (Test-Path -LiteralPath $shortcutPath)) { throw 'Deinstallation ließ Programm oder Startmenü-Eintrag zurück.' }
    Assert-Autostart $false
    if (-not (Test-Path -LiteralPath (Join-Path $profilePath 'settings.json'))) { throw 'Deinstallation entfernte persönliche Einstellungen.' }
}

Install-TestSetup 'erstinstallation'
Assert-Autostart $false
$app = Start-Process -FilePath $appPath -ArgumentList '--minimized' -WindowStyle Hidden -PassThru
try {
    if (-not $app.WaitForInputIdle(20000)) { throw 'Installierte App erreicht keine Bereitschaft.' }
    $app.Refresh()
    if ($app.HasExited -or $app.MainWindowHandle -ne 0) { throw 'Der installierte Tray-Start ist fehlgeschlagen.' }
    $second = Start-Process -FilePath $appPath -WindowStyle Hidden -PassThru
    if (-not $second.WaitForExit(10000)) { throw 'Der zweite Hintergrundstart wurde nicht an das laufende Exemplar abgegeben.' }
    $app.Refresh()
    if ($app.MainWindowHandle -ne 0) { throw 'Wiederholter Hintergrundstart öffnete das Fenster.' }
    $show = Start-Process -FilePath $appPath -ArgumentList '--show' -WindowStyle Hidden -PassThru
    if (-not $show.WaitForExit(10000)) { throw 'Der ausdrückliche Öffnungswunsch wurde nicht weitergeleitet.' }
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do { $app.Refresh(); if ($app.MainWindowHandle -ne 0) { break }; Start-Sleep -Milliseconds 100 } while ([DateTime]::UtcNow -lt $deadline)
    if ($app.MainWindowHandle -eq 0) { throw 'Das Hauptfenster wurde auf ausdrücklichen Wunsch nicht geöffnet.' }
    $window = $app.MainWindowHandle
    $beforeMaximize = New-Object InstallerTestWindowMessages+Rect
    if (-not [InstallerTestWindowMessages]::GetWindowRect($window, [ref]$beforeMaximize)) { throw 'Fenstergröße fehlt.' }
    [InstallerTestWindowMessages]::ClickCaption($window, 1)
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do { if ([InstallerTestWindowMessages]::IsZoomed($window)) { break }; Start-Sleep -Milliseconds 100 } while ([DateTime]::UtcNow -lt $deadline)
    if (-not [InstallerTestWindowMessages]::IsZoomed($window)) { throw 'Der eigene Fensterrahmen lässt sich nicht maximieren.' }
    $maximized = New-Object InstallerTestWindowMessages+Rect
    if (-not [InstallerTestWindowMessages]::GetWindowRect($window, [ref]$maximized)) { throw 'Maximierte Fenstergröße fehlt.' }
    $work = [InstallerTestWindowMessages]::WorkArea($window)
    foreach ($edge in @('Left', 'Top', 'Right', 'Bottom')) {
        if ($maximized.$edge -ne $work.$edge) { throw 'Das maximierte Fenster passt nicht in die Arbeitsfläche.' }
    }
    [InstallerTestWindowMessages]::ClickCaption($window, 1)
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do { if (-not [InstallerTestWindowMessages]::IsZoomed($window)) { break }; Start-Sleep -Milliseconds 100 } while ([DateTime]::UtcNow -lt $deadline)
    $restored = New-Object InstallerTestWindowMessages+Rect
    if ([InstallerTestWindowMessages]::IsZoomed($window) -or -not [InstallerTestWindowMessages]::GetWindowRect($window, [ref]$restored)) {
        throw 'Das maximierte Fenster wurde nicht wiederhergestellt.'
    }
    foreach ($edge in @('Left', 'Top', 'Right', 'Bottom')) {
        if ($restored.$edge -ne $beforeMaximize.$edge) { throw 'Die ursprüngliche Fenstergröße wurde nicht wiederhergestellt.' }
    }
    [InstallerTestWindowMessages]::ClickCaption($window, 2)
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do { $app.Refresh(); if ($app.MainWindowHandle -eq 0) { break }; Start-Sleep -Milliseconds 100 } while ([DateTime]::UtcNow -lt $deadline)
    if ($app.HasExited -or $app.MainWindowHandle -ne 0) { throw 'Minimieren ließ die installierte App nicht im Tray weiterlaufen.' }
    $show = Start-Process -FilePath $appPath -ArgumentList '--show' -WindowStyle Hidden -PassThru
    if (-not $show.WaitForExit(10000)) { throw 'Die Wiederherstellung aus dem Tray wurde nicht weitergeleitet.' }
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do { $app.Refresh(); if ($app.MainWindowHandle -ne 0) { break }; Start-Sleep -Milliseconds 100 } while ([DateTime]::UtcNow -lt $deadline)
    if ($app.MainWindowHandle -eq 0) { throw 'Das minimierte Fenster wurde nicht aus dem Tray geöffnet.' }
    # Echte Windows-Mauseingaben erhalten den Tastenzustand und die Maus-Capture
    # auch zwischen den Prozessen. Nur auf dem oben abgesicherten frischen Runner!
    [InstallerTestWindowMessages]::ClickCaption($app.MainWindowHandle, 0)
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    do { $app.Refresh(); if ($app.MainWindowHandle -eq 0) { break }; Start-Sleep -Milliseconds 100 } while ([DateTime]::UtcNow -lt $deadline)
    if ($app.HasExited -or $app.MainWindowHandle -ne 0) { throw 'Das × ließ die App nicht im Tray weiterlaufen.' }
} finally { if (-not $app.HasExited) { Stop-Process -Id $app.Id; $app.WaitForExit(10000) | Out-Null } }

$settingsPath = Join-Path $profilePath 'settings.json'
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$settings.chatOpenDelayMs = 77
$settings | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $settingsPath -Encoding utf8
$settingsHash = (Get-FileHash -LiteralPath $settingsPath).Hash
$hotkeysHash = (Get-FileHash -LiteralPath (Join-Path $profilePath 'hotkeys.json')).Hash
Install-TestSetup 'autostart-einschalten' @('/TASKS=autostart')
Assert-Autostart $true
# Entspricht dem Abschalten in den Einstellungen. Nur im isolierten Runner-Profil!
Remove-ItemProperty -LiteralPath $runKey -Name 'AoE4-Cheats'
Install-TestSetup 'aktualisierung-nach-app-abwahl'
Assert-Autostart $false
Install-TestSetup 'autostart-erneut-einschalten' @('/TASKS=autostart')
Assert-Autostart $true
Install-TestSetup 'aktualisierung'
Assert-Autostart $true
if ((Get-FileHash -LiteralPath $settingsPath).Hash -ne $settingsHash -or
    (Get-FileHash -LiteralPath (Join-Path $profilePath 'hotkeys.json')).Hash -ne $hotkeysHash) { throw 'Update hat persönliche JSON-Daten verändert.' }
Uninstall-TestSetup 'deinstallation'
Install-TestSetup 'ohne-autostart' @('/TASKS=!autostart')
Assert-Autostart $false
Install-TestSetup 'aktualisierung-ohne-autostart'
Assert-Autostart $false
Uninstall-TestSetup 'abschliessende-deinstallation'
if ((Get-FileHash -LiteralPath $settingsPath).Hash -ne $settingsHash) { throw 'Persönliche Einstellungen wurden bei einer Deinstallation verändert.' }
Write-Output 'Isolierte Erstinstallation, Tray-Start, ausdrückliches Öffnen, Update, Autostart-Auswahl und Deinstallation bestanden.'
