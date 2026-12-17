# Brisa para Windows · versão experimental

Requer Windows 10 ou 11 x64 com .NET Framework 4.8. Para gerar o programa e executar os testes, rode compilar.cmd no Prompt de Comando dentro da pasta do projeto. Abra Brisa.exe como usuário comum. O executável gerado localmente não tem assinatura digital.

## Criar uma nota sem F8

1. No campo do pedido, escreva ou dite somente o texto da nota, por exemplo “Olá, eu sou o Brisa!”.
2. Clique em **Abrir Bloco de Notas e inserir o texto acima**. Esse botão funciona de forma independente de **Iniciar** e do modo **Só orientar**.
3. Deixe a nova janela em foco. O Brisa insere o texto literalmente, sem usar o Codex, capturar a tela ou salvar um arquivo. Use F9 para cancelar antes da inserção e Ctrl+Z no editor para desfazê-la.

Se o Bloco de Notas restaurar um documento ou abrir uma aba em uma janela existente, o Brisa não insere texto. Configure o editor para abrir uma nova janela vazia. As ações propostas pela IA continuam exigindo F8.

## Conectar com o ChatGPT

1. Se já usa o aplicativo Codex, tente **Verificar**. O Brisa procura o CLI no PATH, nas pastas padrão do npm e do usuário e nos recursos do aplicativo Codex, inclusive o pacote OpenAI.Codex da Microsoft Store. Se o CLI estiver indisponível, instale a versão atual do [Codex CLI oficial](https://developers.openai.com/codex/cli/) no Windows, fora do WSL. Exemplo com Node.js LTS e npm no PowerShell, como usuário comum:

   ```powershell
   npm install -g @openai/codex@latest
   codex --version
   ```

2. Reinicie o Brisa. Clique em **Verificar** se já usa o Codex com ChatGPT. Caso contrário, clique em **Conectar** e autorize o login no navegador. Se o navegador não abrir, rode `codex login` no PowerShell e clique em **Verificar**. **Verificar** envia o arquivo de exemplo alvo.jpg incorporado ao programa em uma consulta ao Codex. O teste consome uso do plano, sem capturar sua tela ou mover o mouse. Para passar, o modelo precisa localizar o círculo vermelho e devolver coordenadas válidas. O Brisa primeiro confere o status `Logged in using ChatGPT` de `codex login status`. A sessão é gerenciada pelo CLI, separada da sessão do aplicativo ChatGPT. O aplicativo ChatGPT não precisa estar instalado.
3. Se o CLI usa uma API key e você quiser trocar o método de autenticação, execute `codex logout` seguido de `codex login` e escolha ChatGPT. Isso também muda a sessão dos outros usos desse perfil do Codex. Nenhuma chave é exigida pelo Brisa. Aplicam-se a disponibilidade, os limites e as políticas do Codex na sua conta.
4. Se o programa não encontrar o Codex, confira o PATH. Ele busca codex.exe e o binário nativo do pacote npm global x64. Para instalação personalizada, defina a variável de ambiente BRISA_CODEX_EXE com o caminho absoluto do codex.exe oficial e reinicie o Brisa. Não use um arquivo .cmd ou .ps1. Se uma opção do CLI for incompatível, atualize o Codex antes de iniciar.

## Primeiro uso

1. Abra o Bloco de Notas no monitor principal. Abra o Brisa e clique em **Testar guia**. Após três segundos deve aparecer um círculo. F8 fecha o guia e F9 interrompe a sessão. Esse teste dispensa Codex, internet, login e captura de tela.
2. Com **Só orientar** marcado, pergunte “Onde fica o menu Arquivo?”. Clique em **Iniciar** e use os três segundos para ativar o Bloco de Notas. Confira a indicação ou a resposta.
3. Para testar o controle, desmarque **Só orientar**. Peça “Digite Olá, mundo no campo ativo”. Ative a área de edição no intervalo inicial. Revise o texto proposto. Toque e solte **F8** para executar uma única ação. A próxima captura permite ao modelo avaliar o resultado. Use **F9** para cancelar, editar o pedido e recomeçar. O cancelamento não desfaz ações anteriores.
4. Para falar, use **Ditar** ou Win + H com o cursor no pedido. É o ditado do Windows, sujeito às configurações de microfone, idioma e privacidade da Microsoft. Encerre o ditado e revise o texto antes de iniciar.

## Privacidade e limites

Antes de iniciar, o Brisa verifica a autenticação. Cada etapa real envia ao Codex uma imagem de todo o monitor principal, o pedido e as ações anteriores da sessão, inclusive o texto digitado pelo assistente. Feche dados privados e notificações antes de começar.

O Brisa usa codex exec em modo efêmero e somente leitura, com configuração de usuário ignorada na análise, ferramentas de shell, apps, hooks e pesquisa web desativados. O pedido segue pela entrada padrão. O JPEG, o esquema e a resposta ficam numa pasta Brisa-… em %TEMP% durante a execução. O programa tenta apagá-la ao terminar ou cancelar. Em caso de falha ou encerramento abrupto, podem restar arquivos. Aplicam-se as políticas de dados da conta e os registros do próprio CLI. O Brisa não lê arquivos de credenciais.

Só use em atividades de baixo risco. A IA pode errar posições ou seguir instruções maliciosas visíveis na tela. Confira o alvo, a janela e o efeito de cada ação. A verificação da janela ativa não detecta mudanças dentro da mesma janela. Se a tela mudar, cancele com F9. Evite senhas, pagamentos, terminais, arquivos importantes e ações irreversíveis. Não execute como administrador.

Até 12 ações ou 5 minutos por sessão. Clique simples, duplo e direito, rolagem, teclas selecionadas e digitação de uma linha por vez. Sem arrastar, conversa por voz contínua ou operação em segundo plano. Aplicativos elevados, telas protegidas e alguns jogos podem bloquear captura ou entrada. A velocidade depende do Codex e da rede.

## Verificação

Tests.cs usa respostas simuladas para testar o reconhecimento do tipo de login, validação, modo guia, coordenadas e tamanho da estrutura de entrada x64. Antes de usar em trabalho real, teste também F9 durante a análise, a troca da janela ativa antes de aprovar e o alinhamento do círculo com a escala de tela do seu Windows.
