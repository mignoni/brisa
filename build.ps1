param([string]$Version = '0.0.0')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if ($Version -cnotmatch '^(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})$') {
    throw 'Expected a numeric version like 0.1.0'
}
foreach ($part in $Version.Split('.')) {
    if ([int]$part -gt 65534) { throw 'Version component exceeds 65534' }
}
@"
using System.Reflection;
[assembly: AssemblyTitle("Brisa")]
[assembly: AssemblyProduct("Brisa")]
[assembly: AssemblyVersion("$Version.0")]
[assembly: AssemblyFileVersion("$Version.0")]
[assembly: AssemblyInformationalVersion("$Version")]
"@ | Set-Content Version.g.cs -Encoding ascii
& .\compilar.cmd Version.g.cs
if ($LASTEXITCODE -ne 0) { throw 'Compilation or tests failed' }
$info = (Get-Item Brisa.exe).VersionInfo
if ($info.FileVersion -ne "$Version.0") { throw "Unexpected version $($info.FileVersion)" }
$base = "Brisa-$Version-win-x64"
$out = New-Item -ItemType Directory -Force -Path "dist/$Version"
$exe = Join-Path $out.FullName "$base.exe"
$zip = Join-Path $out.FullName "$base.zip"
Copy-Item Brisa.exe $exe -Force
Compress-Archive -Path Brisa.exe,Brisa.exe.config,README.md,LEIA-ME.md,LICENSE -DestinationPath $zip -Force
Get-FileHash -Algorithm SHA256 -Path $exe,$zip | ForEach-Object {
    "$($_.Hash.ToLowerInvariant())  $(Split-Path $_.Path -Leaf)"
} | Set-Content (Join-Path $out.FullName 'SHA256SUMS.txt') -Encoding ascii
