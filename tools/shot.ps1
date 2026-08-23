# Launches (or reuses) the widget and screenshots its window, cropped to itself.
param(
    [switch]$SkipLaunch,
    [string]$OutPath = "$env:TEMP\shot.png",
    [int]$WaitSeconds = 5
)

Add-Type @"
using System;using System.Text;using System.Runtime.InteropServices;using System.Collections.Generic;
public class ShotProbe {
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr p);
 delegate bool EnumProc(IntPtr h, IntPtr p);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
 [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
 public static List<IntPtr> ForPid(uint pid){ var l=new List<IntPtr>();
   EnumWindows((h,p)=>{ uint q; GetWindowThreadProcessId(h,out q); if(q==pid) l.Add(h); return true; },IntPtr.Zero); return l; }
}
"@

$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'src\GitHubGoal\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\GitHubGoal.exe'

if (-not $SkipLaunch) {
    Get-Process GitHubGoal -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 1
    Start-Process $exe | Out-Null
    Start-Sleep -Seconds $WaitSeconds
}

$proc = Get-Process GitHubGoal -ErrorAction Stop
$rect = $null
foreach ($h in [ShotProbe]::ForPid([uint32]$proc.Id)) {
    $sb = New-Object System.Text.StringBuilder 256
    [void][ShotProbe]::GetClassName($h, $sb, 256)
    if ($sb.ToString() -like 'WinUIDesktop*') {
        $rect = New-Object ShotProbe+RECT
        [void][ShotProbe]::GetWindowRect($h, [ref]$rect)
        break
    }
}
if ($null -eq $rect) { throw 'No WinUI window found.' }

Add-Type -AssemblyName System.Drawing
$w = $rect.R - $rect.L; $h2 = $rect.B - $rect.T
$b = New-Object System.Drawing.Bitmap($w, $h2)
$g = [System.Drawing.Graphics]::FromImage($b)
$g.CopyFromScreen($rect.L, $rect.T, 0, 0, (New-Object System.Drawing.Size($w, $h2)))
$g.Dispose()
$b.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
$b.Dispose()
Write-Output "saved $OutPath ($w x $h2)"
