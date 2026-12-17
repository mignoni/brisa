# Brisa para Windows · versão experimental

Requer Windows 10 ou 11 x64 com .NET Framework 4.8. Para gerar o programa e executar os testes, rode compilar.cmd no Prompt de Comando dentro da pasta do projeto. Abra Brisa.exe como usuário comum. O executável gerado localmente não tem assinatura digital.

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

## Conectar com o ChatGPT

1. Se já usa o aplicativo Codex, tente **Iniciar**. O Brisa procura o CLI no PATH, nas pastas padrão do npm e do usuário e nos recursos do aplicativo Codex, inclusive o pacote OpenAI.Codex da Microsoft Store. Se o CLI estiver indisponível, instale a versão atual do [Codex CLI oficial](https://developers.openai.com/codex/cli/) no Windows, fora do WSL. Exemplo com Node.js LTS e npm no PowerShell, como usuário comum:

   ```powershell
   npm install -g @openai/codex@latest
   codex --version
   ```

2. Reinicie o Brisa e clique em **Iniciar**. O Brisa confere o login do CLI automaticamente. Se for necessário entrar, use **Conectar** e autorize o login no navegador. Se o navegador não abrir, rode `codex login` no PowerShell. A sessão é gerenciada pelo CLI e independe do aplicativo ChatGPT.
3. Se o CLI usa uma API key e você quiser trocar o método de autenticação, execute `codex logout` seguido de `codex login` e escolha ChatGPT. Isso também muda a sessão dos outros usos desse perfil do Codex. Nenhuma chave é exigida pelo Brisa. Aplicam-se a disponibilidade, os limites e as políticas do Codex na sua conta.
4. Se o programa não encontrar o Codex, confira o PATH. Ele busca codex.exe e o binário nativo do pacote npm global x64. Para instalação personalizada, defina a variável de ambiente BRISA_CODEX_EXE com o caminho absoluto do codex.exe oficial e reinicie o Brisa. Não use um arquivo .cmd ou .ps1. Se uma opção do CLI for incompatível, atualize o Codex antes de iniciar.

## Primeiro uso

1. Abra o Bloco de Notas no monitor principal. Abra o Brisa, clique em **Abrir** e selecione **Só orientar** antes de iniciar.
2. Com **Só orientar** marcado, pergunte “Onde fica o menu Arquivo?”. Clique em **Iniciar** e use os três segundos para ativar o Bloco de Notas. Confira a indicação ou a resposta.
3. Para testar o controle, selecione **Confirmar com F8**. Peça “Digite Olá, mundo no campo ativo”. Ative a área de edição no intervalo inicial. Revise o texto proposto. Toque e solte **F8** para executar uma única ação. A próxima captura permite ao modelo avaliar o resultado. Use **F9** para cancelar, editar o pedido e recomeçar. O cancelamento não desfaz ações anteriores.
## Privacidade e limites

Antes de iniciar, o Brisa verifica a autenticação. Cada etapa real envia ao Codex uma imagem de todo o monitor principal, o pedido e as ações anteriores da sessão, inclusive o texto digitado pelo assistente. Feche dados privados e notificações antes de começar.

Para a análise de tela, o Brisa usa codex exec em modo efêmero e somente leitura, com configuração de usuário ignorada na análise, ferramentas de shell, apps, hooks e pesquisa web desativados. O pedido segue pela entrada padrão. O JPEG, o esquema e a resposta ficam numa pasta Brisa-… em %TEMP% durante a execução. O programa tenta apagá-la ao terminar ou cancelar. Em caso de falha ou encerramento abrupto, podem restar arquivos. Aplicam-se as políticas de dados da conta e os registros do próprio CLI. O Brisa não lê arquivos de credenciais.

Só use em atividades de baixo risco. A IA pode errar posições ou seguir instruções maliciosas visíveis na tela. Confira o alvo, a janela e o efeito de cada ação. A verificação da janela ativa não detecta mudanças dentro da mesma janela. Se a tela mudar, cancele com F9. Evite senhas, pagamentos, terminais, arquivos importantes e ações irreversíveis. Não execute como administrador.

Até 12 ações (25 no Automático) ou 5 minutos por tarefa. Clique simples, duplo e direito, rolagem, teclas selecionadas e digitação de uma linha por vez. Sem arrastar, operação em segundo plano. Aplicativos elevados, telas protegidas e alguns jogos podem bloquear captura ou entrada. A velocidade depende do Codex e da rede.

## Verificação

Tests.cs usa respostas simuladas para testar o reconhecimento do tipo de login, validação, modo guia, coordenadas e tamanho da estrutura de entrada x64. Antes de usar em trabalho real, teste também F9 durante a análise, a troca da janela ativa antes de aprovar e o alinhamento do círculo com a escala de tela do seu Windows.
