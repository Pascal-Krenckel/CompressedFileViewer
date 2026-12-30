# Opens one file per format in Notepad++ and compares the text length in the editor with the original size
param([string]$Npp, [string]$Data)
Add-Type @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class W {
  delegate bool CB(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(CB c, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, CB c, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
  static string C(IntPtr h){var s=new StringBuilder(256);GetClassNameW(h,s,256);return s.ToString();}
  static string T(IntPtr h){var s=new StringBuilder(1024);GetWindowTextW(h,s,1024);return s.ToString();}
  public static List<string> Info(uint pid){
    var o=new List<string>();
    EnumWindows((h,l)=>{uint p;GetWindowThreadProcessId(h,out p);if(p==pid&&IsWindowVisible(h)){o.Add("window ["+C(h)+"] "+T(h));
      EnumChildWindows(h,(c,m)=>{if(!IsWindowVisible(c))return true;if(C(c)=="Scintilla"){IntPtr r;SendMessageTimeoutW(c,2006,IntPtr.Zero,IntPtr.Zero,2,5000,out r);o.Add("length "+r);}
        else if(C(h)=="#32770"&&T(c)!="")o.Add("  dialog text: "+T(c));return true;},IntPtr.Zero);}return true;},IntPtr.Zero);
    return o;}
}
'@
$bad = 0
foreach ($e in 'gz','bz2','xz','zst','br') {
  $f = (Resolve-Path "$Data\t.txt.$e").Path
  $p = Start-Process $Npp -ArgumentList '-multiInst','-nosession',"`"$f`"" -PassThru
  Start-Sleep 12
  "=== $e (compressed $((Get-Item $f).Length) bytes)"
  if ($p.HasExited) { "exited with $($p.ExitCode)"; $bad++; continue }
  $i = [W]::Info($p.Id); $i
  if ($i -contains 'length 12345') { 'OK: decompressed' } else { 'FAILED'; $bad++ }
  $p.Refresh(); $p.Modules | Where-Object ModuleName -match 'CompressedFileViewer|liblzma|coreclr' | ForEach-Object { "  loaded $($_.FileName)" }
  Stop-Process -Id $p.Id -Force
}
"failed formats: $bad"
exit $bad
