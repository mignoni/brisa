$ProgressPreference = 'SilentlyContinue'
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force obj | Out-Null
$path = 'obj/w.zip'
$hash = 'ef128016dd1e51c59178c827ed5b8aa3322c57afa8675d930f8109505542ad74'
if (!(Test-Path $path)) {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -UseBasicParsing 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' -OutFile $path
}
$archive = (Resolve-Path $path).Path
$sha = [Security.Cryptography.SHA256]::Create()
try {
    $actual = [BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($archive))).Replace('-', '')
    if ($actual -ne $hash) { throw 'Invalid WebView2 SDK checksum' }
} finally { $sha.Dispose() }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    foreach ($name in 'lib/net462/Microsoft.Web.WebView2.Core.dll','build/native/x64/WebView2Loader.dll','LICENSE.txt','NOTICE.txt') {
        $target = Join-Path "$PSScriptRoot/obj/w" $name
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
        [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry($name), $target, $true)
    }
} finally { $zip.Dispose() }
