#requires -Version 7.2
# For the repository owner, on Windows. Does not install a trust anchor.
[CmdletBinding()]
param([string]$Thumbprint,[switch]$TestOnly)
$ErrorActionPreference = 'Stop'
if ($TestOnly -and (!$env:GITHUB_ACTIONS -or (Get-Command gh).CommandType -ne 'Function')) { throw 'Test requires a mock.' }
if (!$IsWindows -or ($env:GITHUB_ACTIONS -and !$TestOnly)) { throw 'Execute no seu Windows pessoal.' }
if (!$TestOnly -and (Get-Command gh).CommandType -ne "Application") { throw "Use o GitHub CLI oficial." }
$repo = 'mignoni/brisa'
$environment = 'brisa-signing'
$api = "repos/$repo/environments/$environment"
$list = gh api "repos/$repo/environments?per_page=100" | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or $null -eq $list.total_count -or $list.total_count -gt 100) {
    throw 'Nao foi possivel confirmar os ambientes existentes.'
}
if ($environment -notin $list.environments.name) {
    $null = gh api -X PUT $api -F 'deployment_branch_policy[protected_branches]=false' -F 'deployment_branch_policy[custom_branch_policies]=true'
    if ($LASTEXITCODE -ne 0) { throw 'Sem permissao para criar o ambiente.' }
    $null = gh api -X POST "$api/deployment-branch-policies" -f 'name=v*' -f 'type=tag'
    if ($LASTEXITCODE -ne 0) { throw 'Nao foi possivel restringir a tags v*. Nenhum secret foi enviado.' }
}
$settings = gh api $api | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or !$settings.deployment_branch_policy.custom_branch_policies) {
    throw 'Configure o ambiente brisa-signing com acesso limitado a tags v*.'
}
$rules = gh api "$api/deployment-branch-policies" | ConvertFrom-Json
if ($LASTEXITCODE -ne 0 -or $rules.total_count -ne 1 -or $rules.branch_policies[0].type -ne 'tag' -or $rules.branch_policies[0].name -cne 'v*') {
    throw 'O ambiente deve permitir apenas tags v*.'
}
$existing = gh secret list --repo $repo --env $environment --json name | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) { throw 'Sem acesso aos secrets do ambiente.' }
if (!$Thumbprint -and ($existing.name -match '^BRISA_SIGN_')) { throw 'Existem secrets de assinatura. Verifique antes de substituir a chave.' }
$subject = 'CN=Brisa - Mignoni'
$folder = if ($TestOnly) { $env:RUNNER_TEMP } else { $HOME }
$public = Join-Path $folder 'Brisa-CodeSigning.cer'
if (!$Thumbprint -and (Test-Path $public)) { throw 'Ja existe um certificado publico. Confira o Thumbprint antes de retomar.' }
if ($Thumbprint) {
    if ($Thumbprint -notmatch '^[a-fA-F0-9]{40}$') { throw 'Thumbprint invalido.' }
    $cert = Get-Item "Cert:\CurrentUser\My\$Thumbprint"
    if (!$cert.HasPrivateKey -or $cert.Subject -ne $subject) { throw 'Certificado incorreto.' }
} else {
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subject -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyExportPolicy Exportable -KeyUsage DigitalSignature -NotAfter (Get-Date).AddYears(3) -CertStoreLocation Cert:\CurrentUser\My
}
if ((Test-Path $public) -and (Get-FileHash $public).Hash -ne $cert.GetCertHashString('SHA256')) { throw 'Ja existe outro certificado publico neste caminho.' }
[IO.File]::WriteAllBytes($public, $cert.RawData)
Write-Host "Certificado publico: $public"
Write-Host "SHA-256: $((Get-FileHash $public).Hash)"
Write-Host "Thumbprint para retomar: $($cert.Thumbprint)"
try {
    $password = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    $pfx = $cert.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx, $password)
    $password | gh secret set BRISA_SIGN_PASSWORD --repo $repo --env $environment
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao gravar BRISA_SIGN_PASSWORD.' }
    [Convert]::ToBase64String($pfx) | gh secret set BRISA_SIGN_PFX --repo $repo --env $environment
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao gravar BRISA_SIGN_PFX.' }
} finally {
    if ($pfx) { [Array]::Clear($pfx,0,$pfx.Length) }
    $password = $pfx = $null
}
if ($TestOnly) { return }
Write-Host 'Secrets configurados. A chave privada permanece tambem no repositorio pessoal de certificados do Windows.'
