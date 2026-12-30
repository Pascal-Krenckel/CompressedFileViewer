# Prints the CPU architecture of the given DLLs
param([string[]]$Files)
foreach ($f in $Files) {
  if (!(Test-Path $f)) { "MISSING  $f"; continue }
  $b = [IO.File]::ReadAllBytes((Resolve-Path $f)); $pe = [BitConverter]::ToInt32($b, 0x3c)
  $m = [BitConverter]::ToUInt16($b, $pe + 4)
  $n = switch ($m) { 0x8664 {'x64'} 0x14c {'x86/AnyCPU'} 0xAA64 {'ARM64'} default {'{0:X}' -f $m} }
  "$n  $f  $((Get-Item $f).VersionInfo.FileVersion)"
}
