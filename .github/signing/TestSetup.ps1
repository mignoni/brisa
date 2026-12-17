# Test the Windows setup with a local stub. Never contact GitHub or print secret data.
$ErrorActionPreference = 'Stop'
$script:captured = @{}
function gh {
    if ($args[0] -eq 'api') {
        if ($args[1].Contains('environments?')) { return '{"total_count":0,"environments":[]}' }
        if ($args[1] -eq '-X') {
            if ($args[2] -eq 'PUT' -and $args -contains 'deployment_branch_policy[custom_branch_policies]=true') { return }
            if ($args[2] -eq 'POST' -and $args -contains 'type=tag' -and $args -contains 'name=v*') { return }
            throw 'Unexpected deployment policy'
        }
        if ($args[1].EndsWith('/deployment-branch-policies')) {
            return '{"total_count":1,"branch_policies":[{"name":"v*","type":"tag"}]}'
        }
        return '{"deployment_branch_policy":{"custom_branch_policies":true}}'
    }
    if ($args[1] -eq 'list') { return '[]' }
    if ($args[1] -ne 'set') { throw 'Unexpected GitHub call' }
    $script:captured[$args[2]] = ($input | Out-String).Trim()
}
$global:LASTEXITCODE = 0
$null = & "$PSScriptRoot/../../scripts/New-BrisaSigner.ps1" -TestOnly
$cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new(
    [Convert]::FromBase64String($script:captured.BRISA_SIGN_PFX),
    $script:captured.BRISA_SIGN_PASSWORD,
    [Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
try {
    if (!$cert.HasPrivateKey -or $cert.Subject -ne 'CN=Brisa - Mignoni' -or $cert.PublicKey.Key.KeySize -ne 3072) { throw 'Invalid test identity' }
    if ((Get-FileHash "$env:RUNNER_TEMP/Brisa-CodeSigning.cer").Hash -ne $cert.GetCertHashString('SHA256')) { throw 'Certificate mismatch' }
} finally {
    Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)" -DeleteKey
    $cert.Dispose()
}
