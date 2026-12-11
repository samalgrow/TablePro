# Opens the app in light and dark, saves a screenshot of each, and fails unless it stays open and its window wears
# Algrow's colours: black in dark, warm paper in light. Prints algrow-theme.log and crash.log from its data folder.
param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [string] $Shots,
    [Parameter(Mandatory)] [string] $DataDir
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Shots | Out-Null
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Win
{
    public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
}
'@

function Show-Logs {
    foreach ($name in 'algrow-theme.log', 'crash.log') {
        $path = Join-Path $DataDir $name
        if (Test-Path $path) {
            "--- $name"
            Get-Content $path
        }
    }
}

function Save-Screen([string]$path) {
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

$personalize = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
New-Item -Path $personalize -Force | Out-Null
$wrong = @()
foreach ($mode in @(@{ Name = 'light'; Value = 1 }, @{ Name = 'dark'; Value = 0 })) {
    Set-ItemProperty -Path $personalize -Name AppsUseLightTheme -Value $mode.Value -Type DWord
    $process = Start-Process -PassThru $Exe
    $deadline = (Get-Date).AddMinutes(2)
    while (-not $process.HasExited -and $process.MainWindowHandle -eq 0 -and (Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 1
        $process.Refresh()
    }
    if ($process.HasExited) { Show-Logs; throw "The app quit with $($process.ExitCode) ($($mode.Name))" }
    if ($process.MainWindowHandle -eq 0) { Show-Logs; throw "The app showed no window in 2 minutes ($($mode.Name))" }
    [Win]::SetForegroundWindow($process.MainWindowHandle) | Out-Null
    Start-Sleep -Seconds 8
    $path = Join-Path $Shots "$($mode.Name).png"
    Save-Screen $path
    if ($process.HasExited) { Show-Logs; throw "The app quit after it opened ($($mode.Name))" }
    # The window's own background, beside the page.
    $rect = New-Object Win+Rect
    [Win]::GetWindowRect($process.MainWindowHandle, [ref]$rect) | Out-Null
    $bitmap = [System.Drawing.Bitmap]::FromFile($path)
    $pixel = $bitmap.GetPixel($rect.Left + 120, $rect.Top + 600)
    $bitmap.Dispose()
    $hex = '#{0:x2}{1:x2}{2:x2}' -f $pixel.R, $pixel.G, $pixel.B
    "$($mode.Name): window background $hex"
    $algrow = if ($mode.Name -eq 'dark') {
        [Math]::Max($pixel.R, [Math]::Max($pixel.G, $pixel.B)) -le 16
    } else {
        $pixel.R -ge 0xE8 -and ($pixel.R - $pixel.B) -ge 6
    }
    if (-not $algrow) { $wrong += "$($mode.Name) $hex" }
    Stop-Process -Id $process.Id
    Start-Sleep -Seconds 3
}
Show-Logs
if ($wrong) { throw "The window does not wear Algrow's colours: $($wrong -join ', ')" }
