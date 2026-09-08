$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type 'using System; using System.Runtime.InteropServices; public static class NXHover { [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr v); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y); [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p); [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out RECT r); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); public struct RECT {public int L,T,R,B;} public struct POINT {public int X,Y;} }'
[NXHover]::SetThreadDpiAwarenessContext([IntPtr](-4))|Out-Null
$p=Get-Process NovaX|Select-Object -First 1
$r=New-Object NXHover+RECT
[NXHover]::GetWindowRect($p.MainWindowHandle,[ref]$r)|Out-Null
[NXHover]::SetForegroundWindow($p.MainWindowHandle)|Out-Null
$log=@("Process: $($p.Path)","Bounds: $($r.L),$($r.T),$($r.R),$($r.B)")
$xs=@(335,460,585,710,820,935,1105)
$names=@('Execute','Clear','Snippets','Open','Save','Copy','Attach')
for($i=0;$i-lt7;$i++){
 $ok=[NXHover]::SetCursorPos($r.L+$xs[$i],$r.T+680)
 Start-Sleep -Milliseconds 2200
 $pt=New-Object NXHover+POINT
 [NXHover]::GetCursorPos([ref]$pt)|Out-Null
 $log+="$($names[$i]): moved=$ok; pointer=$($pt.X),$($pt.Y)"
 $bmp=[Drawing.Bitmap]::new($r.R-$r.L,180)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.CopyFromScreen($r.L,$r.T+575,0,0,$bmp.Size)
 $bmp.Save((Join-Path $env:TEMP ('novax-elevated-'+$names[$i]+'.png')))
 $g.Dispose();$bmp.Dispose()
 [NXHover]::SetCursorPos($r.L+700,$r.T+350)|Out-Null
 Start-Sleep -Milliseconds 300
}
$log|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'hover-inspect-result.tmp')
