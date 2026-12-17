param([string]$Exe,[string]$Expected)
$ErrorActionPreference='Stop'
Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public class UI {
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,int msg,int w,int l);
 [DllImport("user32.dll")] public static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,IntPtr cls,IntPtr text);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h,int msg,int len,StringBuilder b);
}
'@
function Read-Controls($window) {
    $h=[IntPtr]::Zero
    while (($h=[UI]::FindWindowEx($window,$h,[IntPtr]::Zero,[IntPtr]::Zero)) -ne [IntPtr]::Zero) {
        $b=New-Object System.Text.StringBuilder 1024
        [void][UI]::SendMessage($h,13,1024,$b)
        [pscustomobject]@{ Handle=$h; Text=$b.ToString() }
    }
}
$p=Start-Process -FilePath $Exe -PassThru
try {
    if (!$p.WaitForInputIdle(15000)) { throw 'startup timeout' }
    Start-Sleep 2
    $p.Refresh()
    $w=$p.MainWindowHandle
    if (!$w.ToInt64() -or !$p.Responding) { throw 'no responsive window' }
    Write-Host $p.MainWindowTitle
    $controls=Read-Controls $w
    $controls | Format-Table
    $button=($controls | Where-Object Text -eq 'Testar guia').Handle
    if (!$button) { throw 'Testar guia missing' }
    [void][UI]::PostMessage($button,245,0,0)
    Start-Sleep 5
    if ([UI]::IsWindowVisible($w)) { Read-Controls $w | Format-List; throw 'guide failed' }
    Write-Host 'Guide started'
    [void][UI]::PostMessage($w,786,1,0)
    Start-Sleep 1
    if (![UI]::IsWindowVisible($w)) { throw 'guide did not return' }
    Read-Controls $w | Format-List
    $button=($controls | Where-Object Text -eq 'Verificar').Handle
    [void][UI]::PostMessage($button,245,0,0)
    Start-Sleep 4
    Read-Controls $w | Format-List
    if (!(Read-Controls $w | Where-Object { $_.Text -like "*$Expected*" })) { throw "Expected: $Expected" }
    if ($p.HasExited) { throw 'unexpected exit' }
} finally {
    if (!$p.HasExited) { $p.Kill() }
}
