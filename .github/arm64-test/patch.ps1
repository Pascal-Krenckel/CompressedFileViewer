# Applies the change under test to this checkout. Nothing of it is committed.
param([ValidateSet('platforms-only','full')][string]$Variant)
$proj = 'CompressedFileViewer\CompressedFileViewer.plugin.csproj'; $sln = 'CompressedFileViewer.sln'
$t = [IO.File]::ReadAllText($proj)
$t = $t.Replace('<Platforms>x64;x86</Platforms>', '<Platforms>x64;x86;ARM64</Platforms>')
if ($Variant -eq 'full') {
  $g = "<PropertyGroup Condition=`"'`$(Platform)'=='ARM64'`">`r`n<RuntimeIdentifier>win-arm64</RuntimeIdentifier>`r`n<PlatformTarget>ARM64</PlatformTarget>`r`n</PropertyGroup>`r`n"
  $m = "<PropertyGroup Condition=`"'`$(Platform)'=='x64'`">"
  if (!$t.Contains($m)) { throw 'anchor not found' }
  $t = $t.Replace($m, $g + $m)
  $s = foreach ($l in [IO.File]::ReadAllLines($sln)) {
    $l
    if ($l -match '\|x64') { if ($l -match '\{706231A9') { $l -replace '\|x64\.', '|ARM64.' } else { $l -replace '\|x64', '|ARM64' } }
  }
  [IO.File]::WriteAllLines($sln, [string[]]$s)
}
[IO.File]::WriteAllText($proj, $t)
git diff
