# Run only on disposable Windows runners. No certificate is trusted on a user's PC here.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Directory,
    [Parameter(Mandatory)][string]$Version,
    [switch]$TestOnly
)
$ErrorActionPreference = 'Stop'
if ($Version -cnotmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version' }
$dir = (Resolve-Path -LiteralPath $Directory).Path
$base = "Brisa-$Version-win-x64"
$exe = Join-Path $dir "$base.exe"
$zip = Join-Path $dir "$base.zip"
$cer = Join-Path $dir 'Brisa-CodeSigning.cer'
if ((Get-Item $exe).VersionInfo.FileVersion -ne "$Version.0") { throw 'Wrong EXE version' }
if ((Get-AuthenticodeSignature $exe).Status -ne 'NotSigned') { throw 'Expected unsigned EXE' }
$work = Join-Path $env:RUNNER_TEMP ([guid]::NewGuid().ToString('N'))
$null = New-Item -Type Directory -Path $work
$identity = $null
$root = $null
try {
    Expand-Archive -LiteralPath $zip -DestinationPath $work
    $packed = Join-Path $work 'Brisa.exe'
    if ((Get-FileHash $exe).Hash -ne (Get-FileHash $packed).Hash) { throw 'Original ZIP mismatch' }

    $pfx = Join-Path $work 'signer.pfx'
    if ($TestOnly) {
        $test = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=Brisa Test Only' -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddDays(1)
        try {
            $password = ConvertTo-SecureString ([guid]::NewGuid().ToString('N')) -AsPlainText -Force
            $null = Export-PfxCertificate -Cert $test -FilePath $pfx -Password $password -ChainOption EndEntityCertOnly
        } finally { Remove-Item "Cert:\CurrentUser\My\$($test.Thumbprint)" -DeleteKey }
    } else {
        if ($env:GITHUB_EVENT_NAME -ne 'push' -or $env:GITHUB_REF -cne "refs/tags/v$Version") { throw 'Not a release tag' }
        if (!$env:BRISA_SIGN_PFX -or !$env:BRISA_SIGN_PASSWORD) { throw 'Missing signing secrets. Release blocked.' }
        $password = ConvertTo-SecureString ($env:BRISA_SIGN_PASSWORD.Trim()) -AsPlainText -Force
        [IO.File]::WriteAllBytes($pfx,[Convert]::FromBase64String($env:BRISA_SIGN_PFX))
        $env:BRISA_SIGN_PFX = $env:BRISA_SIGN_PASSWORD = $null
    }
    $identity = Import-PfxCertificate -FilePath $pfx -Password $password -CertStoreLocation Cert:\CurrentUser\My
    Remove-Item -LiteralPath $pfx
    if (@($identity).Count -ne 1 -or !$identity.HasPrivateKey) { throw 'Expected one signing identity' }
    if (!$TestOnly -and $identity.Subject -ne 'CN=Brisa - Mignoni') { throw 'Unexpected certificate subject' }
    if ($identity.NotBefore -gt (Get-Date) -or $identity.NotAfter -le (Get-Date)) { throw 'Invalid certificate dates' }
    if ($identity.Subject -ne $identity.Issuer -or $identity.Extensions['2.5.29.19'].CertificateAuthority) { throw 'Expected a self-signed end entity' }
    $eku = $identity.Extensions['2.5.29.37'].EnhancedKeyUsages
    if ($eku.Count -ne 1 -or $eku[0].Value -ne '1.3.6.1.5.5.7.3.3') { throw 'Expected code signing only' }
    [IO.File]::WriteAllBytes($cer,$identity.RawData)
    $root = Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\Root
    $signed = Set-AuthenticodeSignature -FilePath $exe -Certificate $identity -HashAlgorithm SHA256 -IncludeChain Signer
    if ($signed.Status -ne 'Valid') { throw "Signing failed: $($signed.Status)" }
    Copy-Item -LiteralPath $exe -Destination $packed -Force
    foreach ($file in $exe,$packed) {
        $sig = Get-AuthenticodeSignature -FilePath $file
        if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $identity.Thumbprint) { throw 'Signature verification failed' }
    }
    Compress-Archive -Path "$work/*" -DestinationPath $zip -Force
    Get-FileHash -Algorithm SHA256 -Path $exe,$zip,$cer | ForEach-Object {
        "$($_.Hash.ToLowerInvariant())  $(Split-Path $_.Path -Leaf)"
    } | Set-Content (Join-Path $dir 'SHA256SUMS.txt') -Encoding ascii
    Write-Host "Certificate SHA256 $((Get-FileHash $cer).Hash)"
} finally {
    if ($root) { Remove-Item -LiteralPath "Cert:\LocalMachine\Root\$($root.Thumbprint)" }
    if ($identity) { Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($identity.Thumbprint)" -DeleteKey }
    Remove-Item -LiteralPath $work -Recurse -Force
}
