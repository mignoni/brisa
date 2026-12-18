# Brisa para Windows

[![Windows x64](https://github.com/mignoni/brisa/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/mignoni/brisa/actions/workflows/windows.yml)
[![Licença Apache 2.0](https://img.shields.io/badge/licen%C3%A7a-Apache%202.0-blue)](LICENSE)

[Baixar no GitHub Releases](https://github.com/mignoni/brisa/releases) · [Guia de uso](LEIA-ME.md) · [Compilações](https://github.com/mignoni/brisa/actions/workflows/windows.yml)

O Brisa é um assistente experimental para Windows x64. Você fala um pedido em português. O Brisa usa comandos locais, a acessibilidade do Windows e, quando necessário, imagens da área selecionada analisadas pelo Codex CLI. Ele pode indicar um botão, explicar o próximo passo ou executar uma ação de mouse e teclado.

O programa é independente e não é um produto oficial da OpenAI.

## Novidades da versão 1.0.0

- **Monitor** acompanha o monitor da janela em primeiro plano, inclusive em outra tela. A imagem inclui outros aplicativos visíveis. O padrão é **Monitor inteiro**. Para limitar a captura, escolha **Abrir → Avançadas → Somente a janela ativa** ou diga “use a janela ativa”. Para voltar, diga “use o monitor inteiro”. A opção vale durante esta execução do Brisa.
- **Janela** limita as imagens enviadas à janela ativa no começo da tarefa visual. Se outra janela assumir o foco ou o Windows não fornecer a imagem isolada, a tarefa para. Menus em janelas separadas podem ficar de fora. A análise de mudanças também utiliza pequenas amostras locais da região visível, que não são enviadas.
- Passe o mouse sobre o nome na barra depois de um pedido. A dica mostra quantas ações e consultas ocorreram, tempo até a primeira ação, espera do planejador e tempo total em milissegundos. A medição começa depois da transcrição. O total pode incluir a narração e o marcador visual.
- A captura usa Windows Graphics Capture e Direct3D 11 para ajustar a imagem até 1600 pixels no lado maior. A conversão JPEG ocorre na CPU. Em **Monitor**, o Brisa tenta GDI quando o caminho gráfico não está disponível.
- A voz e o planejamento usam processos distintos do Codex. Ao iniciar a escuta, o Brisa prepara o planejador. Durante transcrições parciais pode consultar a acessibilidade da janela. As ações aguardam a frase final.
- O planejador reaproveita um processo de Codex App Server e abre uma conversa efêmera por imagem. A proposta estruturada pode começar a ser executada enquanto o turno termina. Ações de acessibilidade podem vir em lotes de até quatro. Cliques por posição, teclas e mudanças de aplicativo precisam de nova observação. Se o CLI não suportar o protocolo, o modo de compatibilidade usa uma chamada restrita de codex exec por etapa.
- O Brisa lê até 64 controles visíveis e envia tipos, identificadores e nomes junto com a imagem. Ignora controles identificados como senha. Um nome acessível também pode revelar dados pessoais. Os controles são verificados novamente antes do uso. O Brisa pode focar, preencher um campo vazio, selecionar, marcar, expandir ou acionar botões sem mover o mouse. Ao perder um alvo, descarta a fila e pode refazer o plano até duas vezes.

## Primeira conexão

Ao abrir, o Brisa verifica o que falta para começar. Clique em **Ver detalhes** para consultar as verificações individuais. A verificação não abre o microfone nem captura a tela. Se aparecer **Configurar** na barra, clique para ver as pendências.

| Estado | Como continuar |
| --- | --- |
| Instalar Codex | Use **Baixar Codex** para abrir a página oficial. Após instalar, abra o Codex e clique em **Verificar de novo**. |
| Entrar na conta | Clique em **Entrar com o ChatGPT** e termine o login no navegador. A conexão será verificada novamente. |
| Ajustar Codex | Corrija ou remova a variável BRISA_CODEX_EXE e reinicie o Brisa. |
| Preparar voz | Use **Abrir página da Microsoft** para abrir a página da Microsoft e instalar o runtime Evergreen. |
| Tudo pronto | Clique em **Iniciar**. A conexão com o Realtime e o microfone são verificados nessa etapa. |

O login é consultado localmente com `codex login status`. Uma sessão reconhecida ainda pode ser recusada pelo serviço. Use **Reconectar** para entrar de novo. Se o microfone estiver bloqueado, libere o acesso para aplicativos da área de trabalho e clique em **Verificar de novo** antes de iniciar.

## Barra flutuante

O Brisa abre em uma barra acima da área de trabalho, com o microfone desligado. Arraste o nome ou o texto para mover a barra.

- Durante a escuta, clique no **microfone** e aguarde **Microfone mudo** antes de conversar em particular. O ícone fica vermelho e riscado. Clique nele de novo para voltar a falar com o Brisa.
- No mudo, a chamada continua conectada e o computador envia silêncio. O Windows pode manter o indicador de microfone ativo. As tarefas, a análise de tela e as respostas continuam. O mudo não desfaz áudio já enviado. Para interromper tudo, pressione **F9**. Ao iniciar outra chamada, o microfone volta ligado.

- Clique em **Iniciar**, aguarde **Ouvindo** e faça um pedido em português. O Brisa executa ações automaticamente, sem pedir confirmação. A barra mostra o progresso e a última resposta.
- Use **Abrir** para consultar o histórico, mudar as opções de voz ou conectar a conta. Abrir durante uma ação interrompe a tarefa. Minimize a janela para voltar à barra.
- **Parar** ou **F9** interrompe a tarefa e encerra a escuta. **Iniciar** abre outra chamada. O histórico e as preferências permanecem durante o uso do programa. Uma tarefa interrompida não recomeça sozinha. **×** fecha o programa.

## Preferências e comandos de voz

**Voz contínua** e **Falar respostas** começam ativadas. Para ajustá-las, use as caixas na janela ou diga uma das frases abaixo enquanto a barra indicar **Ouvindo**. O Brisa interpreta esses comandos localmente após receber a transcrição do Codex. Eles não iniciam uma tarefa de controle da tela.

| Diga | Efeito |
| --- | --- |
| “Pare de falar as respostas” | Silencia a leitura e mantém as respostas escritas. |
| “Volte a falar as respostas” | Habilita a leitura das próximas respostas. |
| “Desative a voz contínua” | Encerra a escuta. A partir do próximo **Iniciar**, o microfone fecha após um pedido. |
| “Ative a voz contínua” | Mantém a escuta aberta entre pedidos. |
| “Cancelar” | Interrompe a tarefa atual sem encerrar a escuta contínua. |
| “Desligue o microfone” | Encerra a chamada, como **Parar**. |
| “Nova conversa” | Limpa o histórico e o contexto de tarefas no Brisa. |

Ao desmarcar **Voz contínua** na janela, o próximo pedido será o último da chamada. Para responder a uma pergunta do Brisa nesse modo, clique em **Iniciar** novamente. Se o microfone estiver desligado, use o botão para voltar a falar.

Enquanto a escuta estiver ativa, qualquer voz próxima poderá emitir comandos. A primeira transcrição parcial interrompe uma tarefa em andamento. A transcrição final define o novo pedido. Ações já aplicadas não são desfeitas. Prefira fones para evitar eco.

**Privacidade e uso do plano.** O Realtime recebe áudio do microfone durante a escuta, inclusive sons ao redor. O Brisa não grava arquivos de áudio. A conexão pode consumir limites da conta. O Codex CLI negocia a chamada via WebRTC com seu login do ChatGPT. O acesso depende do CLI e da conta. O Brisa não solicita chave de API nem lê tokens.

O Brisa tenta o protocolo WebRTC v3 do Codex. Se o serviço ou CLI rejeitar a versão ou o modelo antes da conexão, tenta v1 uma vez. Não repete a chamada em caso de recusa de login, falta de permissão ou limite de uso. Uma falha não desmarca a opção de voz nem deixa o microfone ligado.

Se houver erro, anote a etapa e os códigos exibidos abaixo de **Respostas**. HTTP 401 indica recusa de autenticação. Use **Entrar com o ChatGPT** e entre de novo. HTTP 403 indica acesso negado e HTTP 429 pode indicar limite de uso. A versão do CLI aparece quando informada pelo Codex. Não compartilhe tokens nem arquivos de login.

Se a chamada falhar, atualize o Codex e confira o [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) e a permissão de microfone para aplicativos da área de trabalho. Redes que bloqueiam WebRTC podem impedir a conexão.

### Como o Brisa decide quando usar a tela

A voz continua no Realtime do Codex com o login do ChatGPT. Os atalhos abaixo são locais **depois da transcrição**. Eles dispensam a consulta visual e não capturam a tela.

| Experimente dizer | O que acontece |
| --- | --- |
| “Role para baixo”, “mais um pouco” (até 15 segundos depois na mesma janela), “próximo campo”, “selecione tudo”, “maximize a janela”, “aumente o volume”, “abra uma nova aba” | Executa atalhos na janela ativa. |
| “Abra a calculadora” | O Windows recebe o pedido de abertura. Também funciona com Bloco de Notas, Paint, Explorador de Arquivos e Configurações. |
| “Crie uma nota com o texto Comprar café” | O Brisa abre o Bloco de Notas e insere o texto se encontrar um novo editor vazio. |
| “Onde fica o botão Salvar?” | O Brisa usa o Windows UI Automation e destaca o controle quando encontra um único botão visível com esse nome. Também aceita “mostre o campo Nome” e “mostre o menu Arquivo”. |

Se o nome estiver ausente ou ambíguo, o Brisa recorre à análise visual. Pedidos compostos e respostas a perguntas do assistente também seguem para o Codex. A consulta visual inclui a área escolhida, o pedido e o histórico de ações. O modelo pode combinar clique e digitação, busca, criação de nota e abertura de aplicativo. O atalho de navegador abre a página do Google.

Durante a análise, o Brisa acompanha o foco e compara pequenas amostras locais de 80 × 45 pixels a cada 250 ms. Uma mudança ampla pode interromper a tarefa. Antes de clicar, ele compara novamente a região do alvo. Para digitar, verifica se o controle em foco está habilitado e não foi identificado como senha. Controles incompatíveis podem impedir a digitação.

Depois de uma ação, o Brisa amostra a tela em intervalos de pelo menos 80 ms e procura uma imagem diferente e estável. Em telas animadas, ele limita a espera. Se as 14 amostras forem idênticas à imagem enviada, interrompe a tarefa sem repetir a consulta. Um relógio, cursor piscando ou animação pode fazer duas imagens parecerem diferentes. A velocidade depende da rede, do modelo e do programa em uso.

**Use uma área de trabalho sem dados sensíveis.** A classificação de risco depende do modelo e pode falhar. Mudanças dentro da mesma janela e conteúdo malicioso na tela podem induzir cliques incorretos. Não use em tarefas que envolvam pagamentos, exclusão, credenciais, envio de mensagens ou alterações irreversíveis. Mantenha o teclado disponível para F9. Não há garantia de compatibilidade com todos os programas.

## Download e instalação

1. Em [Releases](https://github.com/mignoni/brisa/releases), abra a versão desejada. As versões 0.x são experimentais e aparecem como *Pre-release*.
2. Na seção **Assets**, baixe o arquivo `Brisa-X.Y.Z-win-x64.zip`. Ele inclui o executável, os guias e a licença. Os links automáticos *Source code* contêm os fontes para compilação.
3. Extraia o ZIP em uma pasta sua. Abra `Brisa.exe` como usuário comum. Também há um EXE avulso com a versão no nome.
4. Use **Abrir** para conferir as preferências de voz antes de clicar em **Iniciar**. O modo automático executa ações sem pedir confirmação.

A partir da versão 0.6.2, os binários são publicados sem assinatura digital. Não é preciso instalar um certificado. Confira a origem do download e compare o SHA-256 com o valor correspondente em `SHA256SUMS.txt` da mesma release. Exemplo no PowerShell, dentro da pasta de downloads:

```powershell
Get-FileHash .\Brisa-1.0.0-win-x64.zip -Algorithm SHA256
```

O hash verifica a integridade do arquivo. Ele não identifica o autor do software. Não desative as proteções do Windows para executar o Brisa.

## Requisitos e login

- Windows 10 (build 19041 ou superior) ou Windows 11 x64. O EXE inclui o .NET 10.
- Para recursos de IA, internet, [Codex CLI oficial](https://developers.openai.com/codex/cli/) instalado no Windows e uma conta do ChatGPT com acesso ao Codex. O uso está sujeito aos limites e políticas da conta.
- Para voz, microfone, WebView2 Runtime atualizado e acesso ao Realtime pelo Codex.

**Já usa o aplicativo Codex para Windows?** Aguarde a verificação inicial. O Brisa procura o executável de linha de comando incluído em instalações compatíveis do Codex, inclusive da Microsoft Store. Se aparecer um pedido de login, use **Entrar com o ChatGPT**. A sessão do aplicativo pode ser diferente da disponível para o CLI.

Se o Brisa não encontrar um CLI compatível, instale-o separadamente. Com Node.js LTS e npm disponíveis no PowerShell:

```powershell
npm install -g @openai/codex@latest
codex --version
codex login
codex login status
```

Escolha entrar com o ChatGPT. Se o CLI já usa essa conta, pule o login. Reinicie o Brisa após instalar o CLI. O botão **Entrar com o ChatGPT** também inicia o login pelo navegador. O Brisa usa a sessão do Codex CLI, separada do aplicativo ChatGPT Desktop. Não exige chave de API.

Ao iniciar, o Brisa verifica o login do CLI automaticamente.

## Primeiro pedido

Feche janelas com informações privadas. Abra o Bloco de Notas em branco no monitor desejado. Clique em **Iniciar** e, quando aparecer **Ouvindo**, diga “Digite Bom dia no campo ativo”. A digitação é automática. Pressione **F9** para encerrar.

## Dados, segurança e limites

**Cada consulta visual envia a área escolhida**, incluindo outros aplicativos no modo Monitor. As amostras intermediárias ficam na memória local. Durante a chamada, o áudio do microfone é transmitido enquanto ele não estiver no mudo.

Em modo de compatibilidade, o Brisa cria uma pasta temporária por consulta para o JPEG, o esquema JSON e a resposta. Tenta removê-la ao concluir ou cancelar. Um encerramento abrupto pode deixar arquivos em `%TEMP%`. O CLI é chamado em modo efêmero, com sandbox de leitura. Consulte o [guia de privacidade](LEIA-ME.md#privacidade-e-limites) e as políticas da sua conta.

O modelo pode interpretar mal a interface ou seguir instruções exibidas por terceiros. Mudanças pequenas podem passar despercebidas. Evite senhas, pagamentos, terminais, tarefas administrativas e exclusão de arquivos. O teste automatizado não cobre o login interativo, a precisão em todos os aplicativos ou os efeitos reais de mouse e teclado.

## Diagnóstico

| Sintoma | O que verificar |
| --- | --- |
| Codex CLI não encontrado | Confira se o aplicativo inclui o CLI ou instale o CLI no Windows fora do WSL e reinicie o Brisa. Em instalações personalizadas, configure `BRISA_CODEX_EXE` com o caminho completo do binário oficial `codex.exe`. |
| Sessão recusada ou expirada | Use **Entrar com o ChatGPT**, conclua o login e clique em **Iniciar**. Se o CLI usa uma chave, consulte o [guia](LEIA-ME.md) antes de trocar a sessão. |
| Opção de execução desconhecida | Atualize o Codex CLI e confira a versão com `codex --version`. |
| F9 indisponível | Feche programas que registram os mesmos atalhos globais. |
| Foco alterado ou entrada bloqueada | Ative a janela no monitor desejado. Evite telas protegidas e aplicativos elevados. |

## Compilar e testar localmente

Clone o projeto e, no PowerShell do Windows com o SDK .NET 10, execute:

```powershell
git clone https://github.com/mignoni/brisa.git
cd brisa
.\compilar.cmd
.\Brisa.exe
```

A primeira compilação restaura os pacotes pelo NuGet. O script publica o EXE autossuficiente para win-x64 e roda os testes de lógica sem credenciais. Para reproduzir o empacotamento de uma versão, execute `.\build.ps1 -Version 1.0.0`. Os arquivos ficam em `dist\1.0.0\`. A versão é gravada nas propriedades do EXE e no nome dos arquivos de distribuição.

| Arquivo | Responsabilidade |
| --- | --- |
| [Planner.cs](Planner.cs) | Sessão de planejamento, propostas estruturadas e compatibilidade. |
| [ControlsMap.cs](ControlsMap.cs) | Controle e verificação de elementos do Windows. |
| [Capture.cs](Capture.cs) | Captura de janela e monitor com Direct3D. |
| [App.cs](App.cs) | Interface, marcadores e cancelamento. |
| [Brain.cs](Brain.cs) | Login, integração com Codex, esquema e validação das ações. |
| [Voice.cs](Voice.cs) | Comandos de voz para preferências e controle da sessão. |
| [CodexAudio.cs](CodexAudio.cs) | Sinalização e eventos do Codex Realtime. |
| [FloatingBar.cs](FloatingBar.cs) | Barra flutuante, volume e resposta mais recente. |
| [WebAudio.cs](WebAudio.cs) e [Realtime.html](Realtime.html) | Microfone, áudio de saída e WebRTC via WebView2. |
| [Auto.cs](Auto.cs) | Validação e execução de ações automáticas. |
| [Hybrid.cs](Hybrid.cs) | Atalhos locais, UI Automation, seleção de imagens e monitoramento de mudanças. |
| [Desktop.cs](Desktop.cs) | Captura, coordenadas, verificação de foco e entrada do Windows. |
| [Tests.cs](Tests.cs) | Testes de autenticação simulada, validação, coordenadas e estrutura nativa x64. |

## Publicar uma versão

O teste `Tests.exe --voice` usa dois pares WebRTC locais, áudio sintético e eventos simulados do Codex. Ele não valida o acesso da conta ao serviço nem o microfone físico.

O [workflow Windows x64](.github/workflows/windows.yml) usa o mesmo script de compilação local. Pull requests para `main`, pushes nessa branch e execuções manuais geram artefatos de teste por 14 dias. Compilações sem tag usam `0.0.0` e não publicam releases.

Após revisar o commit, confirmar a compilação e testar o aplicativo, um mantenedor pode publicar uma nova versão com uma tag inédita. Exemplo:

```powershell
git switch main
git pull --ff-only
git tag -a v1.0.0 -m "Brisa 1.0.0"
git push origin v1.0.0
```

O push de uma tag `vX.Y.Z` dispara a compilação no Windows. Se os testes e a verificação da versão passarem, um segundo job confere os hashes e compara o EXE com a cópia dentro do ZIP. Um terceiro job publica os arquivos verificados no GitHub Releases. Apenas o job de publicação recebe permissão de escrita. Tags `v0.*` geram pré-lançamentos. A partir de `v1.0.0`, as releases são estáveis. Para corrigir uma versão publicada, crie outra tag em vez de substituir os arquivos.

## Contribuições e licença

Ao relatar um erro, informe as versões do Windows, do Brisa e do Codex CLI e os passos para reproduzir com dados fictícios. Remova credenciais, dados privados e capturas sensíveis. Para mudanças de código, rode `compilar.cmd` e descreva o que foi testado no Windows.

Código distribuído sob a [Apache License 2.0](LICENSE). O acesso ao Codex segue os termos do serviço.
