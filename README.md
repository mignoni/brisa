# Brisa para Windows

[![Windows x64](https://github.com/mignoni/brisa/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/mignoni/brisa/actions/workflows/windows.yml)
[![Licença Apache 2.0](https://img.shields.io/badge/licen%C3%A7a-Apache%202.0-blue)](LICENSE)

[Baixar no GitHub Releases](https://github.com/mignoni/brisa/releases) · [Guia de uso](LEIA-ME.md) · [Compilações](https://github.com/mignoni/brisa/actions/workflows/windows.yml)

O Brisa é um assistente experimental para Windows x64. Você escreve ou dita um pedido em português. O Brisa envia uma imagem do monitor principal ao Codex CLI e mostra a resposta sobre a janela em uso. Ele pode indicar um botão, explicar o próximo passo ou propor uma ação de mouse e teclado.

O programa é independente e não é um produto oficial da OpenAI.

## Barra flutuante

O Brisa abre em uma barra acima da área de trabalho, com o microfone desligado. Arraste o nome ou o texto para mover a barra.

- Clique em **Iniciar** na barra para ativar a voz. Aguarde **Ouvindo** e fale. O modo inicial é **Automático**, sem confirmação por F8. Durante a escuta, o Codex recebe áudio contínuo. Cada etapa de uma tarefa envia a tela principal.
- A barra mostra o andamento e a resposta mais recente, mesmo com o som desligado. Ela se oculta brevemente para capturar a tela e executar ações de mouse.
- Clique em **Abrir** para ler respostas longas, consultar o histórico, digitar um pedido, conectar a conta ou mudar o modo. Abrir durante uma ação interrompe a tarefa. A escuta continua. Minimize a janela para voltar à barra.
- **Parar** ou **F9** encerra a escuta e interrompe a tarefa. **×** fecha o programa.

## Modos e comandos de voz

- **Só orientar** responde ou aponta um local.
- **Confirmar com F8** mostra cada proposta antes de executá-la.
- **Automático** vem selecionado e executa ações sem F8. Comece com algo simples, como “Abra a Calculadora e calcule 25 vezes 8” ou “No navegador, localize a palavra garantia nesta página”. Use F9 para interromper. Isso não desfaz ações anteriores.

### Uma sessão para vários pedidos

**Recurso experimental.** O Brisa usa o Codex CLI autenticado com o ChatGPT para negociar uma chamada de áudio Realtime via WebRTC (`thread/realtime/start`). É preciso que o CLI e a conta tenham acesso ao Realtime do Codex. O login por si só não garante acesso. Não há download de modelo local ou transcrição alternativa. Se o áudio falhar, use texto. O app não acessa tokens da sessão nem pede uma chave de API.

1. Na janela completa, marque **Voz contínua** e clique em **Iniciar** com o campo vazio. Se já houver um pedido no campo, ele também será iniciado. Para usar apenas texto, desmarque a opção.
2. Leia as respostas na área **Respostas**, mesmo com **Falar respostas** desmarcado. O texto continua disponível após F9. Use **Nova conversa** para limpar o histórico da janela.
3. Quando aparecer **Ouvindo**, fale um pedido curto, faça uma pausa e confira o que foi entendido. A barra mostra o volume do microfone padrão. Se ela não se mover, verifique a entrada padrão e a permissão para aplicativos da área de trabalho em Configurações do Windows > Privacidade > Microfone.
4. Para mudar uma tarefa enquanto ela está sendo executada, comece a falar. A primeira transcrição parcial recebida cancela a tarefa. Se o serviço só enviar a frase completa, o cancelamento acontece quando ela chegar. Apenas a transcrição final do usuário inicia outra tarefa. Ações já aplicadas não são desfeitas. No modo automático, não há confirmação antes de executar. Evite conversas paralelas, vídeos e ambientes ruidosos.
5. Diga **cancelar** para parar a tarefa sem desligar a escuta. Diga **desligar microfone**, clique em **Parar** ou pressione **F9** para encerrar. Prefira F9 quando precisar parar imediatamente. A escuta permanece ativa entre pedidos, inclusive durante a análise da tela.

**Privacidade e uso do plano.** A sessão envia áudio contínuo do microfone padrão, inclusive sons e vozes ao redor, ao serviço Realtime. A conexão permanece aberta entre pedidos e pode consumir limites da conta. O Brisa não grava arquivos de áudio. O Codex recebe também texto e capturas do monitor principal ao executar tarefas. Pressione F9 ao terminar.

**Falar respostas** habilita a saída de áudio da chamada Realtime. Use fones para evitar que o microfone capture as respostas. Com a voz contínua desligada, a leitura de respostas a pedidos digitados usa a voz SAPI do Windows. **Nova conversa** limpa o contexto de tarefas no aplicativo. Para reiniciar também a chamada, pressione F9 e inicie novamente.

O Brisa tenta o protocolo WebRTC v3 do Codex. Se o serviço ou CLI rejeitar a versão ou o modelo antes da conexão, tenta v1 uma vez. Não repete a chamada em caso de recusa de login, falta de permissão ou limite de uso. Uma falha não desmarca a opção de voz nem deixa o microfone ligado.

Se houver erro, anote a etapa e os códigos exibidos abaixo de **Respostas**. HTTP 401 indica recusa de autenticação. Use **Conectar** e entre de novo. HTTP 403 indica acesso negado e HTTP 429 pode indicar limite de uso. A versão do CLI aparece quando informada pelo Codex. Não compartilhe tokens nem arquivos de login.

Se a chamada falhar, atualize o Codex e confira o [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) e a permissão de microfone para aplicativos da área de trabalho. Redes que bloqueiam WebRTC podem impedir a conexão. Uma recusa de acesso à conta pode ocorrer mesmo com o teste de visão aprovado.

O modo automático envia ao Codex a imagem do monitor principal, o pedido e os passos anteriores a cada consulta. Pode combinar foco e digitação, buscar texto, criar uma nota e abrir alguns aplicativos diretamente. O atalho de navegador abre a página do Google. Outros aplicativos dependem da interface visível. A latência varia com a rede, o modelo e o número de consultas.

**Use uma área de trabalho sem dados sensíveis.** A classificação de risco depende do modelo e pode falhar. Mudanças dentro da mesma janela e conteúdo malicioso na tela podem induzir cliques incorretos. Não use em tarefas que envolvam pagamentos, exclusão, credenciais, envio de mensagens ou alterações irreversíveis. Mantenha o teclado disponível para F9. Não há garantia de compatibilidade com todos os programas.

## Download e instalação

1. Em [Releases](https://github.com/mignoni/brisa/releases), abra a versão desejada. As versões 0.x são experimentais e aparecem como *Pre-release*.
2. Na seção **Assets**, baixe o arquivo `Brisa-X.Y.Z-win-x64.zip`. Ele inclui o executável, a configuração do .NET, os guias e a licença. Os links automáticos *Source code* contêm os fontes para compilação.
3. Extraia o ZIP em uma pasta sua. Abra `Brisa.exe` como usuário comum. Também há um EXE avulso com a versão no nome.
4. Use **Abrir** para escolher o modo antes de clicar em **Iniciar**. O modo automático executa ações sem pedir confirmação.

Os binários não têm assinatura digital. Confira a origem do download e compare o SHA-256 com o valor correspondente em `SHA256SUMS.txt` da mesma release. Exemplo no PowerShell, dentro da pasta de downloads:

```powershell
Get-FileHash .\Brisa-0.5.0-win-x64.zip -Algorithm SHA256
```

O hash verifica a integridade do arquivo. Ele não identifica o autor do software. Não desative as proteções do Windows para executar o Brisa.

## Requisitos e login

- Windows 10 ou 11 x64 com .NET Framework 4.8.
- Para recursos de IA, internet, [Codex CLI oficial](https://developers.openai.com/codex/cli/) instalado no Windows e uma conta do ChatGPT com acesso ao Codex. O uso está sujeito aos limites e políticas da conta.
- Para voz, microfone, WebView2 Runtime atualizado e acesso ao Realtime pelo Codex.

**Já usa o aplicativo Codex para Windows?** Clique primeiro em **Iniciar**. O Brisa procura o executável de linha de comando incluído em instalações compatíveis do Codex, inclusive da Microsoft Store. Se aparecer um pedido de login, use **Conectar**. A sessão do aplicativo pode ser diferente da disponível para o CLI.

Se o Brisa não encontrar um CLI compatível, instale-o separadamente. Com Node.js LTS e npm disponíveis no PowerShell:

```powershell
npm install -g @openai/codex@latest
codex --version
codex login
codex login status
```

Escolha entrar com o ChatGPT. Se o CLI já usa essa conta, pule o login. Reinicie o Brisa após instalar o CLI. O botão **Conectar** também inicia o login pelo navegador. O Brisa usa a sessão do Codex CLI, separada do aplicativo ChatGPT Desktop. Não exige chave de API.

Ao iniciar, o Brisa verifica o login do CLI automaticamente.

## Primeira tarefa

Abra o Bloco de Notas em branco no monitor principal. Feche janelas e notificações com informações privadas.

| Modo | Pedido de exemplo | Resultado esperado |
| --- | --- | --- |
| Só orientar | Onde fica o menu Arquivo? | Um marcador sobre o menu ou uma explicação. |
| Controle | Digite Bom dia no campo ativo. | Uma prévia do texto para aprovação. |

Selecione o modo, informe a tarefa e inicie. Em modo guiado ou com confirmação, há três segundos para ativar a janela desejada. No automático, deixe-a logo atrás do Brisa antes de começar. O monitor principal é analisado novamente após a execução de uma etapa.

O controle permite cliques simples, duplos e direitos, rolagem, teclas selecionadas e digitação de uma linha com até 300 caracteres. Cada tarefa dura até cinco minutos ou 12 ações (25 no Automático). Não há suporte para arrastar, controle de vários monitores.

## Dados, segurança e limites

**Iniciar envia o monitor principal inteiro**, inclusive o que aparece fora da janela ativa. A cada etapa, o Codex recebe a imagem, o pedido e o histórico de ações da tarefa. Isso vale também para o modo de orientação. Com voz ativa, há transmissão contínua de áudio.

O Brisa cria uma pasta temporária por consulta para o JPEG, o esquema JSON e a resposta. Tenta removê-la ao concluir ou cancelar. Um encerramento abrupto pode deixar arquivos em `%TEMP%`. O CLI é chamado em modo efêmero, com sandbox de leitura. Consulte o [guia de privacidade](LEIA-ME.md#privacidade-e-limites) e as políticas da sua conta.

O modelo pode interpretar mal a interface ou seguir instruções exibidas por terceiros. A checagem da janela ativa não detecta alterações dentro da mesma janela. Evite senhas, pagamentos, terminais, tarefas administrativas e exclusão de arquivos. O teste automatizado não cobre o login interativo, a precisão em todos os aplicativos ou os efeitos reais de mouse e teclado.

## Diagnóstico

| Sintoma | O que verificar |
| --- | --- |
| Codex CLI não encontrado | Confira se o aplicativo inclui o CLI ou instale o CLI no Windows fora do WSL e reinicie o Brisa. Em instalações personalizadas, configure `BRISA_CODEX_EXE` com o caminho completo do binário oficial `codex.exe`. |
| Sessão recusada ou expirada | Use **Conectar**, conclua o login e clique em **Iniciar**. Se o CLI usa uma chave, consulte o [guia](LEIA-ME.md) antes de trocar a sessão. |
| Opção de execução desconhecida | Atualize o Codex CLI e confira a versão com `codex --version`. |
| F8 ou F9 indisponível | Feche programas que registram os mesmos atalhos globais. |
| Foco alterado ou entrada bloqueada | Ative a janela no monitor principal. Evite telas protegidas e aplicativos elevados. |

## Compilar e testar localmente

Clone o projeto e, no PowerShell do Windows com .NET Framework 4.8, execute:

```powershell
git clone https://github.com/mignoni/brisa.git
cd brisa
.\compilar.cmd
.\Brisa.exe
```

A primeira compilação baixa o SDK Microsoft.Web.WebView2 1.0.2903.40 do NuGet e confere o SHA-256 antes da extração. O script usa o compilador C# do Framework e roda os testes de lógica sem credenciais. Para reproduzir o empacotamento de uma versão, execute `.\build.ps1 -Version 0.5.0`. Os arquivos ficam em `dist\0.5.0\`. A versão é gravada nas propriedades do EXE e no nome dos arquivos de distribuição.

| Arquivo | Responsabilidade |
| --- | --- |
| [App.cs](App.cs) | Interface, marcadores, aprovação e cancelamento. |
| [Brain.cs](Brain.cs) | Login, integração com Codex, esquema e validação das ações. |
| [Voice.cs](Voice.cs) | Comandos de parada e leitura local no modo texto. |
| [CodexAudio.cs](CodexAudio.cs) | Sinalização e eventos do Codex Realtime. |
| [FloatingBar.cs](FloatingBar.cs) | Barra flutuante, volume e resposta mais recente. |
| [WebAudio.cs](WebAudio.cs) e [Realtime.html](Realtime.html) | Microfone, áudio de saída e WebRTC via WebView2. |
| [Auto.cs](Auto.cs) | Validação e execução de ações automáticas. |
| [Desktop.cs](Desktop.cs) | Captura, coordenadas, verificação de foco e entrada do Windows. |
| [Tests.cs](Tests.cs) | Testes de autenticação simulada, validação, coordenadas e estrutura nativa x64. |

## Publicar uma versão

O teste `Tests.exe --voice` usa dois pares WebRTC locais, áudio sintético e eventos simulados do Codex. Ele não valida o acesso da conta ao serviço nem o microfone físico.

O [workflow Windows x64](.github/workflows/windows.yml) usa o mesmo script de compilação local. Pull requests para `main`, pushes nessa branch e execuções manuais geram artefatos de teste por 14 dias. Compilações sem tag usam `0.0.0` e não publicam releases.

Após revisar o commit, confirmar a compilação e testar o aplicativo, um mantenedor pode publicar uma nova versão com uma tag inédita. Exemplo:

```powershell
git switch main
git pull --ff-only
git tag -a v0.5.0 -m "Brisa 0.5.0"
git push origin v0.5.0
```

O push de uma tag `vX.Y.Z` dispara a compilação no Windows. Se os testes e a verificação da versão passarem, um segundo job confere os hashes e compara o EXE com a cópia dentro do ZIP. Um terceiro job publica os arquivos verificados no GitHub Releases. Apenas o job de publicação recebe permissão de escrita. Tags `v0.*` geram pré-lançamentos. A partir de `v1.0.0`, as releases são estáveis. Para corrigir uma versão publicada, crie outra tag em vez de substituir os arquivos.

## Contribuições e licença

Ao relatar um erro, informe as versões do Windows, do Brisa e do Codex CLI e os passos para reproduzir com dados fictícios. Remova credenciais, dados privados e capturas sensíveis. Para mudanças de código, rode `compilar.cmd` e descreva o que foi testado no Windows.

Código distribuído sob a [Apache License 2.0](LICENSE). O acesso ao Codex segue os termos do serviço.
