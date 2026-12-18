# Brisa para Windows · versão experimental

Requer Windows 10 (build 19041 ou superior) ou Windows 11 x64. O EXE inclui o .NET 10. Para gerar o programa e executar os testes, instale o SDK .NET 10 e rode compilar.cmd no Prompt de Comando dentro da pasta do projeto. Abra Brisa.exe como usuário comum. O executável gerado localmente não tem assinatura digital.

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
| “Role para baixo”, “próximo campo”, “selecione tudo”, “maximize a janela”, “aumente o volume”, “abra uma nova aba” | Executa atalhos na janela ativa. |
| “Abra a calculadora” | O Windows recebe o pedido de abertura. Também funciona com Bloco de Notas, Paint, Explorador de Arquivos e Configurações. |
| “Crie uma nota com o texto Comprar café” | O Brisa abre o Bloco de Notas e insere o texto se encontrar um novo editor vazio. |
| “Onde fica o botão Salvar?” | O Brisa usa o Windows UI Automation e destaca o controle quando encontra um único botão visível com esse nome. Também aceita “mostre o campo Nome” e “mostre o menu Arquivo”. |

Se o nome estiver ausente ou ambíguo, o Brisa recorre à análise visual. Pedidos compostos e respostas a perguntas do assistente também seguem para o Codex. A consulta visual inclui a área escolhida, o pedido e o histórico de ações. O modelo pode combinar clique e digitação, busca, criação de nota e abertura de aplicativo. O atalho de navegador abre a página do Google.

Durante a análise, o Brisa acompanha o foco e compara pequenas amostras locais de 80 × 45 pixels a cada 250 ms. Uma mudança ampla pode interromper a tarefa. Antes de clicar, ele compara novamente a região do alvo. Para digitar, verifica se o controle em foco está habilitado e não foi identificado como senha. Controles incompatíveis podem impedir a digitação.

Depois de uma ação, o Brisa amostra a tela em intervalos de pelo menos 80 ms e procura uma imagem diferente e estável. Em telas animadas, ele limita a espera. Se as 14 amostras forem idênticas à imagem enviada, interrompe a tarefa sem repetir a consulta. Um relógio, cursor piscando ou animação pode fazer duas imagens parecerem diferentes. A velocidade depende da rede, do modelo e do programa em uso.

**Use uma área de trabalho sem dados sensíveis.** A classificação de risco depende do modelo e pode falhar. Mudanças dentro da mesma janela e conteúdo malicioso na tela podem induzir cliques incorretos. Não use em tarefas que envolvam pagamentos, exclusão, credenciais, envio de mensagens ou alterações irreversíveis. Mantenha o teclado disponível para F9. Não há garantia de compatibilidade com todos os programas.

## Conectar com o ChatGPT

1. Se já usa o aplicativo Codex, aguarde a verificação inicial. O Brisa procura o CLI no PATH, nas pastas padrão do npm e do usuário e nos recursos do aplicativo Codex, inclusive o pacote OpenAI.Codex da Microsoft Store. Se o CLI estiver indisponível, instale a versão atual do [Codex CLI oficial](https://developers.openai.com/codex/cli/) no Windows, fora do WSL. Exemplo com Node.js LTS e npm no PowerShell, como usuário comum:

   ```powershell
   npm install -g @openai/codex@latest
   codex --version
   ```

2. Reinicie o Brisa e clique em **Iniciar**. O Brisa confere o login do CLI automaticamente. Se for necessário entrar, use **Entrar com o ChatGPT** e autorize o login no navegador. Se o navegador não abrir, rode `codex login` no PowerShell. A sessão é gerenciada pelo CLI e independe do aplicativo ChatGPT.
3. Se o CLI usa uma API key e você quiser trocar o método de autenticação, execute `codex logout` seguido de `codex login` e escolha ChatGPT. Isso também muda a sessão dos outros usos desse perfil do Codex. Nenhuma chave é exigida pelo Brisa. Aplicam-se a disponibilidade, os limites e as políticas do Codex na sua conta.
4. Se o programa não encontrar o Codex, confira o PATH. Ele busca codex.exe e o binário nativo do pacote npm global x64. Para instalação personalizada, defina a variável de ambiente BRISA_CODEX_EXE com o caminho absoluto do codex.exe oficial e reinicie o Brisa. Não use um arquivo .cmd ou .ps1. Se uma opção do CLI for incompatível, atualize o Codex antes de iniciar.

## Primeiro pedido

Feche janelas com informações privadas. Abra o Bloco de Notas em branco no monitor desejado. Clique em **Iniciar** e, quando aparecer **Ouvindo**, diga “Digite Bom dia no campo ativo”. A digitação é automática. Pressione **F9** para encerrar.

## Privacidade e limites

Antes de iniciar, o Brisa verifica a autenticação. Cada consulta visual envia ao Codex uma imagem da área selecionada, o pedido e as ações anteriores da sessão, inclusive o texto digitado pelo assistente. Feche dados privados e notificações antes de começar.

Em modo de compatibilidade, o Brisa usa codex exec em modo efêmero e somente leitura, com configuração de usuário ignorada na análise, ferramentas de shell, apps, hooks e pesquisa web desativados. O pedido segue pela entrada padrão. O JPEG, o esquema e a resposta ficam numa pasta Brisa-… em %TEMP% durante a execução. O programa tenta apagá-la ao terminar ou cancelar. Em caso de falha ou encerramento abrupto, podem restar arquivos. Aplicam-se as políticas de dados da conta e os registros do próprio CLI. O Brisa não lê arquivos de credenciais.

Só use em atividades de baixo risco. A IA pode errar posições ou seguir instruções maliciosas visíveis na tela. Confira o alvo, a janela e o efeito de cada ação. Mudanças pequenas dentro da janela podem passar despercebidas. Se a tela mudar, cancele com F9. Evite senhas, pagamentos, terminais, arquivos importantes e ações irreversíveis. Não execute como administrador.

Até 25 ações ou 5 minutos por tarefa. Clique simples, duplo e direito, rolagem, teclas selecionadas e digitação de uma linha por vez. Sem arrastar, operação em segundo plano. Aplicativos elevados, telas protegidas e alguns jogos podem bloquear captura ou entrada. A velocidade depende do Codex e da rede.

## Verificação

Tests.cs usa respostas simuladas para testar o reconhecimento do tipo de login, validação, modo guia, coordenadas e tamanho da estrutura de entrada x64. Antes de usar em trabalho real, teste também F9 durante a análise, a troca da janela ativa durante a tarefa e o alinhamento do círculo com a escala de tela do seu Windows.
