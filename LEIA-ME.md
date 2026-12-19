# Guia de uso do Brisa para Windows

Este guia acompanha o aplicativo. Você pode ler o arquivo em um editor de texto ou abrir a [versão online](https://github.com/mignoni/brisa/blob/main/LEIA-ME.md).

[Primeiro uso](#primeiro-uso) · [Barra e voz](#barra-e-voz) · [Comandos](#comandos-para-experimentar) · [Problemas comuns](#problemas-comuns) · [Privacidade](#privacidade-e-limites)

## Primeiro uso

### 1. Prepare o computador

Você precisa de Windows 10 x64 a partir da compilação 19041 ou Windows 11 x64, uma conexão com a internet, microfone e uma conta do ChatGPT com acesso ao Codex e à voz em tempo real. O Brisa inclui o .NET 10 e dispensa chave de API.

Baixe o aplicativo na [página de versões](https://github.com/mignoni/brisa/releases/latest). Em **Assets**, escolha apenas um formato.

- **EXE** para abrir diretamente.
- **ZIP** para guardar também o guia e a licença. Extraia tudo e abra `Brisa.exe`.
- Os pacotes *Source code* são para quem quer compilar o programa.

O Windows pode avisar que o fornecedor é desconhecido. [Confira o arquivo](#como-conferir-o-arquivo) antes de executar. Use uma conta comum do Windows, sem elevar permissões.

### 2. Conecte sua conta

1. Abra o Brisa. Ele aparece como uma barra flutuante. Enquanto verifica a instalação, o microfone fica desligado.
2. Se a barra exibir **Tudo pronto**, siga para a próxima etapa. Caso contrário, clique em **Configurar**.
3. Se aparecer **Instale o Codex**, clique em **Baixar Codex**, instale o aplicativo oficial para Windows e abra-o. Se já estiver instalado, abra-o e clique em **Verificar de novo** no Brisa.
4. Ao ver **Entre com o ChatGPT**, clique em **Entrar com o ChatGPT**. Escolha a conta no navegador e conclua a autorização. O Brisa confere a conexão automaticamente.
5. Se o Brisa pedir um componente para a voz, use **Abrir página da Microsoft** e instale o [WebView2 Runtime Evergreen](https://developer.microsoft.com/microsoft-edge/webview2/). Clique em **Verificar de novo**.
6. Procure **ChatGPT conectado** na janela. **Ver detalhes** mostra o que foi encontrado. **Voltar** retorna ao resumo. Minimize a janela para voltar à barra.

A verificação inicial confirma o login local. O Brisa testa a conexão de voz e o acesso ao microfone ao iniciar a escuta.

### 3. Escolha a área que o Brisa pode ver

Antes de falar, feche ou oculte informações privadas. Em **Abrir → Avançadas**, escolha uma opção.

| Opção | Quando usar | O que pode aparecer na imagem |
| --- | --- | --- |
| **Monitor inteiro** | Trabalhar entre aplicativos. É o padrão ao abrir o programa. | Tudo que estiver visível no monitor da janela ativa, incluindo notificações. Com várias telas, acompanha o aplicativo em primeiro plano. |
| **Somente a janela ativa** | Pedir ajuda em um documento ou sistema específico. | A janela escolhida no início da tarefa visual. Menus ou avisos em janelas separadas podem ficar de fora. |

No modo de janela, o Brisa interrompe a tarefa se outra janela assumir o foco ou se a captura isolada falhar. Para continuar, ative a janela desejada e repita o pedido. A preferência vale até fechar o Brisa.

### 4. Faça um teste simples

1. Abra o Bloco de Notas com um documento vazio e deixe-o em primeiro plano. Evite iniciar o teste sobre um terminal.
2. Clique em **Iniciar** na barra. Aguarde **Ouvindo**.
3. Diga **“Abra a calculadora”**. A Calculadora deve abrir, e a barra deve mostrar uma resposta. Esse pedido testa o reconhecimento de voz e um atalho local.
4. Para testar a leitura da tela, com a Calculadora ativa, pergunte **“Qual aplicativo está aberto e o que aparece no visor?”**. Aguarde a resposta antes de mudar de janela.
5. Pressione **F9**. A escuta termina e a barra volta a oferecer **Iniciar**.

> O Brisa pode operar o mouse e o teclado sem pedir aprovação a cada passo. Acompanhe o que ele faz. **F9 interrompe o trabalho em andamento**, mas não desfaz ações já aplicadas.

## Ícones da barra

Passe o mouse sobre um ícone para ver sua função. O texto ao lado do logo indica o estado da conexão.

| Ícone | Ação |
| --- | --- |
| Microfone | Silencia ou reativa sua voz durante a chamada. Quando está vermelho e riscado, a tarefa e as respostas continuam sem enviar sua voz. |
| Triângulo ou quadrado | **Iniciar** a escuta ou **Parar** a chamada e a tarefa (F9). Se faltar uma configuração, aparece uma engrenagem para **Configurar**. |
| Janela | **Abrir** as respostas e preferências. Minimize a janela para voltar à barra. |
| × | Encerrar o Brisa. |

O Brisa abre uma vez por sessão do Windows. Se perder a barra, abra o EXE novamente. A barra reaparece no monitor do ponteiro ou a janela de preferências volta à frente. Para atualizar, feche todas as barras pelo **×** e atualize seus atalhos para o EXE novo. Cópias anteriores à 1.0.4 ainda podem abrir várias barras se você executar o arquivo antigo.

## Ferramentas do Codex

Use o Codex atualizado com o login do ChatGPT. Para testar, deixe a voz contínua ligada e uma janela comum em primeiro plano. Não use dados sensíveis.

### Organizar Downloads

1. Diga **“Quantos arquivos há em Downloads por tipo?”** para consultar as categorias compatíveis.
2. Diga **“Organize Downloads por tipo”**. Confira as contagens da prévia. Para prosseguir, diga **“Confirmar organização”** em até 60 segundos. Outro pedido, “Cancelar”, uma nova conversa ou F9 invalida a confirmação.
3. Confira os arquivos na própria pasta Downloads. A organização move todos os arquivos compatíveis da prévia, sem escolher nomes ou filtros. Arquivos novos, alterados em tamanho ou data, bloqueados ou com conflito de nome são ignorados. A interrupção não desfaz movimentos concluídos.

O Brisa usa somente o nível principal de Downloads em disco local fixo, até 5 mil arquivos examinados e 500 elegíveis para mover. Ignora links diretos, arquivos ocultos e do sistema. Cria subpastas **Documentos** (PDF, DOCX, TXT, XLSX, CSV, PPTX), **Imagens** (PNG, JPG, JPEG, WEBP, GIF), **Instaladores** (MSI, EXE) e **Compactados** (ZIP, 7Z, RAR) conforme necessário. Arquivos em uso, inclusive o próprio Brisa, podem permanecer no lugar.

### Somar vendas e criar gráficos

1. Abra [vendas.xlsx](https://mignoni.github.io/brisa/vendas.xlsx) no Excel para Windows e deixe a folha Vendas ativa. A integração experimental precisa do aplicativo instalado. Se o Excel bloquear o acesso, use uma tabela local de teste e mantenha as proteções do Office.
2. Diga **“Na planilha, some a quantidade por produto e mostre os cinco maiores”**. Confira Café (27), Chá (21), Água (19), Suco (14) e Leite (9).
3. Diga **“Na planilha, crie um gráfico de colunas dos cinco produtos mais vendidos por quantidade”**. O Brisa abre outra pasta de trabalho. Confira o gráfico e salve manualmente se quiser.
4. Ainda na mesma conversa, com o novo gráfico ativo, diga **“Agora transforme em gráfico de pizza”**. O Brisa verifica se é o último gráfico que criou.

Use uma tabela simples, cabeçalhos na primeira linha da área usada, nomes em texto e quantidades numéricas. Evite subtotais, filtros e linhas ocultas, pois entram na soma. O limite é de 10 mil linhas de dados, 2 a 32 colunas e até 20 grupos no resultado. Se houver dúvida, repita o pedido completo indicando as colunas. O Brisa não procura planilhas no disco.

### Usar um sistema pelo navegador

Abra uma página de teste com um campo vazio identificado como Nome. Diga **“Preencha o campo Nome com Ana”**. O Codex pode escolher controles de acessibilidade, conferir o retorno e pedir outro lote ou uma imagem. A disponibilidade depende do navegador e da página. Não há acesso direto ao banco de dados do sistema. Revise antes de enviar qualquer formulário.

## Novos comandos

### Navegador e janelas

1. Abra a [página de pedidos fictícios](https://mignoni.github.io/brisa/teste.html) em uma janela comum do Edge e mantenha essa página na frente. Use o navegador que já está aberto, sem instalar extensão ou ativar depuração.
2. Diga **“Preencha o campo Nome com Ana”**. Confira o valor e diga **“Clique em Consultar”**. Devem aparecer os pedidos 101 e 103.
3. Pergunte **“Qual é o total dos pedidos visíveis?”**. Compare com R$ 180,00. O Brisa pode usar uma imagem se o navegador não expuser a tabela. A leitura de texto ou de células pode ser parcial.
4. Diga **“Clique em Limpar”** para recomeçar. Pressione **F9** para interromper.

| Diga | Resultado e limites |
| --- | --- |
| “Liste as abas” | Mostra até 12 títulos que o navegador expõe ao Windows. |
| “Ative a aba Pedidos” | Requer um título visível, exato e único. Não troca de aba se houver ambiguidade. |
| “Liste as janelas” ou “Ative a janela Calculadora” | Consulta títulos no modo Monitor. A troca exige correspondência única e depende das regras de foco do Windows. |
| “Janela à esquerda”, “Janela à direita” ou “Restaure a janela” | Solicita o posicionamento da janela em primeiro plano. |
| “Procure nos arquivos contrato” | Abre a busca do Windows. O índice e as pastas incluídas determinam os resultados. |
| “Leia a tela localmente” | Reconhece texto na área de captura escolhida com o OCR do Windows. |
| “Leia a janela localmente” | Limita o OCR à janela ativa. |
| “Localize a palavra Total” | Indica uma palavra única na imagem por três segundos, sem clicar. |

O suporte aos controles varia por site e navegador. Listas virtuais, telas de acesso remoto e páginas desenhadas em canvas podem não expor itens. O OCR local depende dos idiomas e recursos de reconhecimento instalados. Se indisponível, esses comandos locais param sem enviar a imagem ao modelo.

### Arquivos, área de transferência e Office

- **“Leia o arquivo copiado”**. Selecione um arquivo no Explorador e pressione Ctrl+C. Use um arquivo local de até 16 MB. O Brisa mostra até 1.800 caracteres de TXT em UTF-8, corpo do DOCX, primeira planilha física do XLSX, primeiro slide do PPTX ou primeira página do PDF via OCR. A leitura é uma prévia simples, sem recálculo, formatação ou interpretação de fórmulas. Pode incluir dados ocultos da planilha.
- **“Leia a área de transferência”** ou **“Leia a imagem copiada”**. Exibe texto ou reconhece texto da imagem. Use somente conteúdo não sensível. As leituras locais e as listas de janelas e abas ficam por escrito em Respostas, mesmo com a narração ligada. A fala que solicita a ação continua usando o Codex.
- **“Crie um documento com o texto Resumo da reunião”**. Também aceita “uma apresentação”, “uma planilha”, “um e-mail” ou “um compromisso”. Requer o aplicativo Office correspondente instalado, com automação clássica disponível. Produz um rascunho, uma capa, uma célula, o corpo da mensagem ou o assunto do compromisso. Revise, complete e salve manualmente. O comando não envia mensagens nem convites.
- **“Desfaça a organização de Downloads”**. Tenta restaurar os arquivos movidos na última organização enquanto o processo continuar aberto. Ignora conflitos e alterações detectadas por data ou tamanho. Pastas criadas permanecem. Fechar o Brisa ou iniciar outra organização descarta o histórico anterior. Não é uma reversão geral dos cliques do assistente.

### Salvar uma rotina ou um lembrete

Diga **“Salve a rotina trabalho com abra o bloco de notas e depois maximize a janela”** no modo Monitor. Depois use “Mostre a rotina trabalho”, “Execute a rotina trabalho”, “Liste as rotinas” ou “Esqueça a rotina trabalho”. Salvar novamente com o mesmo nome substitui a rotina.

O Brisa aceita até 20 rotinas de 6 passos. Separe os passos por “e depois”. Use os comandos exatos “abra a calculadora”, “abra o bloco de notas”, “abra o paint”, “abra o explorador de arquivos”, “maximize a janela”, “restaure a janela”, “janela à esquerda”, “janela à direita”, “abra uma nova aba”, “vá para o início” e “vá para o fim”. Os nomes e comandos ficam em `%LOCALAPPDATA%\Brisa\rotinas.json`. Não use nomes privados. Não há gravação automática das suas ações. Se a janela esperada não estiver ativa, confira o foco e repita o pedido.

Para um lembrete visual, diga **“Lembre-me em 15 minutos de revisar os pedidos”** ou **“Lembre-me a cada 30 minutos de descansar”**. Só o último lembrete fica ativo enquanto o Brisa estiver aberto. Ele pode atrasar durante uma tarefa. Diga **“Cancelar lembrete”** para removê-lo. F9 interrompe as ações e a chamada, mas não apaga o lembrete.

### Integração local opcional (MCP)

Por padrão, o Brisa não se conecta a servidores MCP. Para consultar um servidor local que você já conhece e controla, crie `%LOCALAPPDATA%\Brisa\mcp.json` com a porta e o nome exato de uma ferramenta. Exemplo para um servidor seu que ofereça a ferramenta status:

```json
{"Port":8099,"Tool":"status"}
```

Diga **“Consulte a integração local”**. O cliente conecta a `http://127.0.0.1:8099/mcp` no exemplo, sem credenciais ou redirecionamentos. Exige MCP 2025-06-18 sobre HTTP com retorno JSON, uma ferramenta marcada como leitura e sem parâmetros obrigatórios. O Brisa chama a ferramenta sem argumentos e mostra o texto localmente. A declaração de leitura é fornecida pelo servidor, não garante o comportamento dele. Verifique o serviço antes de configurar. Remova o arquivo para desativar.

## Barra e voz

| Controle | Como usar |
| --- | --- |
| **Iniciar** | Abre uma chamada e liga o microfone. |
| **Ícone do microfone** | Durante a escuta, clique e aguarde **Microfone mudo**. O ícone fica vermelho e riscado. Clique outra vez e aguarde **Ouvindo** para voltar a dar comandos. |
| **Parar** ou **F9** | Interrompe a tarefa e encerra a chamada. Funciona também no mudo. |
| **Abrir** | Mostra respostas, conta e preferências. Abrir durante uma tarefa interrompe a execução. Minimize a janela para voltar à barra. |
| **Nova conversa** | Limpa as respostas e o contexto de tarefas no Brisa quando ele está livre. |
| **×** | Fecha o programa. |

Arraste o nome ou o texto da barra para movê-la. Após uma tarefa, passe o ponteiro sobre o nome para consultar o tempo de resposta e quantas ações, consultas de planejamento e imagens foram usadas. O intervalo médio é exibido quando a execução tem várias etapas medidas.

### Conversar em particular

Clique no **microfone** antes de começar a conversa e espere a confirmação de mudo. O Brisa envia silêncio e ignora comandos de voz enquanto estiver no mudo. O Windows pode continuar indicando que o microfone está em uso porque a chamada segue aberta.

**A tarefa, o compartilhamento de imagens e as respostas continuam.** Para interromper também essas atividades, use **F9**. O mudo não apaga áudio já enviado. Uma nova chamada começa com o microfone ligado.

### Ler respostas ou falar um pedido por vez

Em **Abrir**, as duas opções abaixo vêm marcadas.

- **Falar respostas** controla a voz do Brisa. Desmarque para ler as respostas na barra e em **Respostas**. O microfone continua ouvindo.
- **Voz contínua** mantém a escuta entre pedidos. Ao desmarcar, o microfone fecha após o próximo pedido. Para responder a uma pergunta do Brisa, clique novamente em **Iniciar**.

Com a voz contínua ligada, você pode corrigir um pedido enquanto o Brisa trabalha. Ele tenta interromper a tarefa assim que começa a reconhecer outra fala. Vozes próximas também podem provocar interrupções. Use fones para reduzir o eco.

## Comandos para experimentar

Diga uma frase por vez. Para os exemplos de digitação, use textos fictícios.

| Diga | Resultado esperado |
| --- | --- |
| “Crie uma nota com o texto Comprar café” | Abre o Bloco de Notas e insere o texto se encontrar uma nova janela vazia. |
| “Onde fica o botão Salvar?” | Destaca o controle, se conseguir identificá-lo. |
| “Abra a busca” | Envia Ctrl+F ao programa ativo. |
| “Role para baixo” e depois “Mais um pouco” | Repete a rolagem na mesma janela se o segundo pedido chegar em até 15 segundos. |
| “Abra uma nova aba” | Abre uma aba em um navegador compatível. |
| “Use a janela ativa” ou “Use o monitor inteiro” | Muda a área de captura dos próximos pedidos. |
| “Pare de falar as respostas” ou “Volte a falar as respostas” | Desliga ou liga a leitura em voz alta. |
| “Desative a voz contínua” | Encerra a escuta e passa a aceitar um pedido por chamada. |
| “Ative a voz contínua” | Mantém a escuta entre pedidos. |
| “Cancelar” | Interrompe a tarefa atual. A escuta contínua permanece disponível. |
| “Desligue o microfone” ou “Pausar” | Encerra a chamada. Use o ícone de microfone se quiser manter a tarefa em andamento. |
| “Nova conversa” | Limpa o histórico local da conversa. |

## Problemas comuns

| O que aconteceu | O que fazer |
| --- | --- |
| O Brisa abriu só uma barra | É o comportamento esperado. Clique em **Abrir** para ver a janela completa. |
| O Codex já está instalado e o Brisa não encontra minha conta | Confira a [instalação e o login](#se-o-codex-já-está-instalado). |
| Aparece **Ajustar Codex** | Confira o [caminho personalizado](https://github.com/mignoni/brisa#requisitos-e-login) e reinicie o Brisa. |
| O microfone não capta minha voz | Confira se a barra indica **Microfone mudo**. Em **Configurações → Sistema → Som**, selecione e teste o microfone. Procure **Privacidade do microfone** no Windows e permita o acesso para aplicativos da área de trabalho. |
| A resposta aparece, mas não ouço nada | Confira **Falar respostas**, o volume e a saída de áudio selecionada no Windows. |
| O login funciona, mas a voz falha | Atualize o Codex e o WebView2. Verifique se a conta permite voz em tempo real e se a rede permite chamadas WebRTC. |
| Aparece 401, 403 ou 429 | Para 401, entre de novo. Para 403, confira a permissão da conta ou organização. Para 429, verifique os limites de uso e tente mais tarde. |
| O atalho F9 está indisponível | Libere F9 em outros programas e tente iniciar novamente. |
| A janela mudou ou o alvo sumiu | Confira o que já foi executado. Volte ao aplicativo, aguarde o carregamento e peça apenas o que falta. |
| O Bloco de Notas abriu uma aba vazia | Configure-o para abrir em nova janela ou abra uma nota vazia e peça para digitar nela. |

### Se o Codex já está instalado

O Brisa usa o login do Codex para Windows. Uma sessão no aplicativo ChatGPT ou em outro ambiente, como o WSL, pode ser diferente. Tente **Verificar de novo**. Para trocar a sessão, encerre a escuta com **F9**, clique em **Abrir → Reconectar** e conclua no navegador.

Se o aplicativo instalado não incluir um executável compatível, consulte o [guia oficial do Codex CLI](https://developers.openai.com/codex/cli/). Quem já tem Node.js LTS e npm pode instalar a ferramenta pelo PowerShell do Windows como usuário comum.

```powershell
npm install -g @openai/codex@latest
codex --version
codex login status
```

Se o resultado for `Logged in using ChatGPT`, reabra o Brisa. Se precisar entrar, execute `codex login` e escolha o ChatGPT. Uma mudança de conta pode afetar outras ferramentas que usam o mesmo Codex. O Brisa não exige chave de API.

### Como conferir o arquivo

O Brisa é distribuído sem assinatura digital. Se o SmartScreen exibir um aviso, confira a origem antes de executar. Na mesma versão do GitHub, baixe `SHA256SUMS.txt`. No PowerShell, dentro da pasta do download, execute o comando correspondente ao seu arquivo. Ajuste a versão no nome se necessário.

```powershell
Get-FileHash .\Brisa-2.0.0-win-x64.exe -Algorithm SHA256
Get-FileHash .\Brisa-2.0.0-win-x64.zip -Algorithm SHA256
```

Compare o valor de **Hash** com a linha do mesmo arquivo no texto baixado. Se houver diferença, não abra o arquivo. O hash confere a integridade do download, mas não comprova a identidade do fornecedor. Mantenha as proteções do Windows ativadas.

## Privacidade e limites

- **Áudio.** Enquanto estiver ouvindo, o Brisa transmite o som do microfone ao serviço de voz do Codex, inclusive sons próximos. O Brisa não grava arquivos de áudio. Mesmo atalhos locais dependem da transcrição da fala.
- **Ferramentas.** O planejador pode receber o pedido e contagens de Downloads, cabeçalhos da tabela ou nomes dos controles acessíveis. Pedidos de leitura podem compartilhar com o Codex trechos de texto, células e seleções da janela ativa. A classificação dos arquivos e a soma das linhas são locais. Se **Falar respostas** estiver ativo, o texto para narração pode incluir nomes e totais do ranking. A captura de janela limita imagens, não essas ferramentas.
- **Tela.** Uma consulta visual pode enviar a área escolhida, o pedido, os passos anteriores, textos digitados pelo assistente e nomes de controles visíveis. As amostras intermediárias de detecção de mudanças ficam na memória local. A análise de acessibilidade pode começar durante sua fala.
- **Dados temporários.** No modo de compatibilidade, o Brisa usa arquivos temporários para a imagem, o formato da resposta e o resultado. Tenta apagá-los ao terminar. Uma queda pode deixar arquivos em `%TEMP%`. Aplicam-se as políticas da conta e os registros do Codex.
- **Segurança.** O modelo pode interpretar mal a interface ou seguir instruções maliciosas na tela. Evite senhas, pagamentos, exclusões, publicação de mensagens e tarefas administrativas. O modo de janela limita imagens e não isola a execução do restante do computador.
- **Limites.** Cada tarefa tem até 25 etapas ou cinco minutos. Aplicativos elevados, telas protegidas e alguns jogos podem impedir a captura ou o controle. O tempo de resposta varia com a rede e a conta. Voz e análise visual podem consumir os limites do plano.

Se o problema continuar, [relate o erro no GitHub](https://github.com/mignoni/brisa/issues) com a versão do Brisa, a versão do Windows, a mensagem exibida e um exemplo reproduzível. Remova informações pessoais. Nunca publique chaves, códigos de acesso ou arquivos de login.
