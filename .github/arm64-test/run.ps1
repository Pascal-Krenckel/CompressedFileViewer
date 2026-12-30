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
  [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
  // Deletes the first line and saves the file with Notepad++'s own command
  public static void EditAndSave(uint pid){
    EnumWindows((h,l)=>{uint p;GetWindowThreadProcessId(h,out p);if(p==pid&&C(h)=="Notepad++"){IntPtr r;
      EnumChildWindows(h,(c,m)=>{if(IsWindowVisible(c)&&C(c)=="Scintilla"){SendMessageTimeoutW(c,2338,IntPtr.Zero,IntPtr.Zero,2,5000,out r);}return true;},IntPtr.Zero);
      PostMessageW(h,0x111,(IntPtr)41006,IntPtr.Zero);}return true;},IntPtr.Zero);}
  public static List<string> Info(uint pid){
    var o=new List<string>();
    EnumWindows((h,l)=>{uint p;GetWindowThreadProcessId(h,out p);if(p==pid&&IsWindowVisible(h)){o.Add("window ["+C(h)+"] "+T(h));
      EnumChildWindows(h,(c,m)=>{if(!IsWindowVisible(c))return true;if(C(c)=="Scintilla"){IntPtr r;SendMessageTimeoutW(c,2006,IntPtr.Zero,IntPtr.Zero,2,5000,out r);o.Add("length "+r);}
        else if(C(h)=="#32770"&&T(c)!="")o.Add("  dialog text: "+T(c));return true;},IntPtr.Zero);}return true;},IntPtr.Zero);
    return o;}
}
'@
$cfg = Join-Path (Split-Path $Npp) 'plugins\Config'
New-Item -ItemType Directory -Force $cfg | Out-Null
# All algorithms are disabled by default
'{"version":5,"gZipSettings":{"isEnabled":true,"extensions":[".gz"]},"bZip2Settings":{"isEnabled":true,"extensions":[".bz2"]},"xzSettings":{"isEnabled":true,"extensions":[".xz"]},"zstdSettings":{"isEnabled":true,"extensions":[".zst"]},"brotliSettings":{"isEnabled":true,"extensions":[".br"]}}' |
  Set-Content "$cfg\CompressedFileViewer.config"
$bad = 0
$runs = foreach ($e in 'gz','bz2','xz','zst','br') {
  $f = (Resolve-Path "$Data\t.txt.$e").Path
  [pscustomobject]@{ E = $e; F = $f; P = Start-Process $Npp -ArgumentList '-multiInst','-nosession',"`"$f`"" -PassThru }
}
Start-Sleep 20
foreach ($r in $runs) {
  "=== $($r.E) (compressed $((Get-Item $r.F).Length) bytes)"
  if ($r.P.HasExited) { "exited with $($r.P.ExitCode)"; $bad++; continue }
  $i = [W]::Info($r.P.Id); $i
  if ($i -contains 'length 12345') { 'OK: decompressed' } else { 'FAILED'; $bad++ }
  $r.P.Refresh(); $r.P.Modules | Where-Object ModuleName -match 'CompressedFileViewer|liblzma|coreclr' | ForEach-Object { "  loaded $($_.FileName)" }
  [W]::EditAndSave($r.P.Id)
}
Start-Sleep 8
foreach ($r in $runs) { "after save $($r.E): $((Get-Item $r.F).Length) bytes"; [W]::Info($r.P.Id); Stop-Process -Id $r.P.Id -Force }
"failed formats: $bad"
exit $bad
