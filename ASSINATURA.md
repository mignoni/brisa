# Assinatura do Brisa no Windows

A versão 0.6.0 e as anteriores foram distribuídas sem assinatura digital. O novo fluxo assina o EXE de cada versão com Authenticode e SHA-256, reconstrói o ZIP e publica o certificado público separado. Compilações de teste e locais continuam sem assinatura de distribuição.

A assinatura é autoassinada. O nome “Brisa - Mignoni” foi escolhido pelo projeto. Nenhuma autoridade externa verificou essa identidade. O SmartScreen ainda pode avisar sobre reputação insuficiente.

## Configuração única para o proprietário do repositório

Para usar uma chave criada no seu próprio Windows, instale o PowerShell 7.2 ou superior, Git e GitHub CLI. Entre no GitHub CLI com a conta que administra o repositório. O script cria o ambiente `brisa-signing` se ele ainda não existir e restringe o acesso a **tags** `v*`. Se já existir, o script só prossegue se essa for a única regra de implantação. Ele não altera ambientes existentes. Proteja também a criação de tags e as alterações de workflows. Quem puder executar workflows com esses secrets pode usar a chave para assinar outros programas. Considere exigir aprovação dos deployments.

No PowerShell 7, dentro do repositório atualizado, confira o script antes de rodar.

```powershell
gh auth login
Get-Content .\scripts\New-BrisaSigner.ps1
.\scripts\New-BrisaSigner.ps1
```

O script gera uma chave RSA de 3072 bits com certificado de três anos, exclusivo para assinatura de código. A chave fica no repositório pessoal do Windows. O script envia o PFX e uma senha aleatória pelos canais de entrada do GitHub CLI para os secrets `BRISA_SIGN_PFX` e `BRISA_SIGN_PASSWORD` do ambiente. O PFX não é gravado no projeto. Guarde uma cópia de segurança criptografada da chave em local seguro. Não envie o PFX, senha ou token por chat, issue ou commit.

O arquivo público fica em `$HOME\Brisa-CodeSigning.cer`. Guarde o SHA-256 exibido para verificar a origem dos downloads. Se a gravação dos secrets falhar, use `.\scripts\New-BrisaSigner.ps1 -Thumbprint VALOR` com a impressão de 40 caracteres exibida pelo script para reutilizar a mesma chave. Essa opção substitui os dois secrets.

Depois de configurar os secrets, publique uma **nova** tag como indicado no README. A assinatura não altera releases anteriores. A compilação falha se a assinatura estiver ausente ou inválida. O fluxo não usa carimbo de tempo externo. Renove a chave e assine uma nova versão antes do vencimento. A confiança na nova chave precisa ser configurada novamente.

## Instalação opcional para o usuário atual

Instale somente em um computador que você administra. Se você gerou a chave, use o arquivo público local. Caso tenha baixado `Brisa-CodeSigning.cer` de uma release, confirme o SHA-256 com o proprietário por um canal independente. Comparar somente com o arquivo de hashes da mesma página não autentica a origem.

1. No PowerShell, execute `Get-FileHash "$HOME\Brisa-CodeSigning.cer" -Algorithm SHA256`. Ajuste o caminho se baixou em outra pasta.
2. Confira o hash e abra o arquivo `.cer` com um duplo clique. Confira o nome do titular, a validade e a finalidade **Assinatura de código**. Não instale em caso de divergência.
3. Clique em **Instalar Certificado**, escolha **Usuário Atual** e depois **Colocar todos os certificados no repositório a seguir**.
4. Selecione **Autoridades de Certificação Raiz Confiáveis**. Confira o aviso antes de concluir. Cancele se não tiver certeza. Essa confiança se estende a outros programas assinados pela mesma chave e não fica limitada ao Brisa. Não é necessário instalar um PFX, desativar o Defender ou alterar o SmartScreen.

Para verificar um EXE assinado, abra o PowerShell na pasta do download. Substitua o nome pelo arquivo da sua versão.

```powershell
$sig = Get-AuthenticodeSignature .\Brisa-X.Y.Z-win-x64.exe
$sig.Status
$sig.SignerCertificate.Subject
$sig.SignerCertificate.Thumbprint
```

Depois da instalação, espere o status `Valid` e confira a impressão digital com a do certificado instalado. Se o arquivo tiver sido alterado, se aparecer outro assinante ou se a assinatura falhar, não execute.

## Remover a confiança

Abra `certmgr.msc` com **Win + R**. Em **Autoridades de Certificação Raiz Confiáveis → Certificados**, localize **Brisa - Mignoni**, confira a impressão digital e exclua apenas essa entrada. Isso não remove o aplicativo nem a chave privada do repositório pessoal do proprietário.
