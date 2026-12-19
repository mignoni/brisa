<img src="https://raw.githubusercontent.com/mignoni/brisa/main/assets/brisa.png" width="76" alt="Logo do Brisa">

# Brisa para Windows

[![Windows x64](https://github.com/mignoni/brisa/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/mignoni/brisa/actions/workflows/windows.yml)
[![Licença Apache 2.0](https://img.shields.io/badge/licen%C3%A7a-Apache%202.0-blue)](LICENSE)

O Brisa é um assistente de voz em português para Windows. Peça para abrir um aplicativo, localizar um botão ou explicar o que aparece na tela. Ele usa sua conta do ChatGPT pelo Codex, sem chave de API. É um projeto experimental independente da OpenAI.

**[Baixar o EXE 2.0.0 para Windows x64](https://github.com/mignoni/brisa/releases/download/v2.0.0/Brisa-2.0.0-win-x64.exe)** · [ZIP com guias](https://github.com/mignoni/brisa/releases/download/v2.0.0/Brisa-2.0.0-win-x64.zip) · [Última versão](https://github.com/mignoni/brisa/releases/latest)

[Site do Brisa](https://mignoni.github.io/brisa/) · [Guia de uso](LEIA-ME.md) · [Problemas comuns](LEIA-ME.md#problemas-comuns) · [Privacidade](LEIA-ME.md#privacidade-e-limites) · [Desenvolvimento](https://github.com/mignoni/brisa/blob/main/CONTRIBUTING.md)

## Comece em cinco passos

> **F9 interrompe a tarefa e desliga a escuta.** O Brisa pode clicar e digitar automaticamente. Feche documentos privados e notificações antes de começar. Por padrão, uma consulta visual inclui o monitor inteiro da janela ativa.

1. **Abra o Brisa.** Execute o EXE como usuário comum. Se escolheu o ZIP, extraia os arquivos e abra `Brisa.exe`. A barra aparece com o microfone desligado.
2. **Confira a barra.** Se aparecer **Tudo pronto**, prossiga. Se aparecer uma engrenagem, clique nela e siga as [instruções de conexão](#requisitos-e-login).
3. **Escolha o que compartilhar.** Para limitar as imagens a uma janela, use **Abrir → Avançadas → Somente a janela ativa**. Minimize a janela do Brisa para voltar à barra.
4. **Faça o primeiro pedido.** Deixe uma janela comum em primeiro plano, clique em **Iniciar** e aguarde **Ouvindo**. Diga **“Abra a calculadora”**. A Calculadora do Windows deve abrir. A resposta aparece na barra.
5. **Encerre o teste.** Pressione **F9** ou clique em **Parar**. Para sair do aplicativo, clique em **×**.

## Experimente o Brisa 2.0 sem extensão

Abra os [pedidos de exemplo](https://mignoni.github.io/brisa/teste.html) no Edge. Com a página em primeiro plano, diga **“Preencha o campo Nome com Ana”** e depois **“Clique em Consultar”**. O filtro deve mostrar dois pedidos no total de R$ 180,00.

O Brisa trabalha com o navegador aberto usando a acessibilidade do Windows. Ele consulta controles, aguarda eventos e pode ler amostras de tabelas quando solicitado. A análise visual continua disponível se a interface não expuser os dados necessários. Não é preciso configurar uma porta de depuração.

Confira os [novos comandos](LEIA-ME.md#novos-comandos) para abas, janelas, OCR local, busca, arquivos copiados, rascunhos do Office, rotinas, lembretes, integração local opcional e reversão da última organização de Downloads.

## Ferramentas do Codex no Brisa 2.0

Você continua usando a conta do ChatGPT pelo Codex. O Brisa oferece ao modelo as ferramentas permitidas para o pedido e valida cada escolha no Windows. Experimente com dados fictícios.

| Diga | O que acontece |
| --- | --- |
| “Organize Downloads por tipo.” | Veja as contagens antes de decidir. Só a frase **“Confirmar organização”** move os arquivos da prévia para subpastas. |
| “Na planilha, crie um gráfico de colunas dos cinco produtos mais vendidos por quantidade.” | Abra a [planilha de teste](https://mignoni.github.io/brisa/vendas.xlsx) no Excel para Windows. O Brisa soma as quantidades e cria outro livro sem salvar. Café deve liderar com 27. |
| “Preencha o campo Nome com Ana.” | Na janela ativa, o Brisa tenta usar os controles identificados pelo Windows antes de enviar uma imagem. |

Veja [limites, dados compartilhados e comandos](LEIA-ME.md#ferramentas-do-codex). A integração com o Excel é experimental.

## Ícones da barra

![Barra flutuante do Brisa em escuta](https://raw.githubusercontent.com/mignoni/brisa/main/docs/imagens/barra.png)

Passe o mouse sobre um ícone para ver sua função. O texto ao lado do logo indica o estado da conexão.

| Ícone | Ação |
| --- | --- |
| Microfone | Silencia ou reativa sua voz durante a chamada. Quando está vermelho e riscado, a tarefa e as respostas continuam sem enviar sua voz. |
| Triângulo ou quadrado | **Iniciar** a escuta ou **Parar** a chamada e a tarefa (F9). Se faltar uma configuração, aparece uma engrenagem para **Configurar**. |
| Janela | **Abrir** as respostas e preferências. Minimize a janela para voltar à barra. |
| × | Encerrar o Brisa. |

O Brisa abre uma vez por sessão do Windows. Se perder a barra, abra o EXE novamente. A barra reaparece no monitor do ponteiro ou a janela de preferências volta à frente. Para atualizar, feche todas as barras pelo **×** e atualize seus atalhos para o EXE novo. Cópias anteriores à 1.0.4 ainda podem abrir várias barras se você executar o arquivo antigo.

## O que você quer silenciar?

| Quero… | Como fazer | O que continua |
| --- | --- | --- |
| Conversar com alguém sem dar comandos | Clique no ícone do microfone e espere **Microfone mudo**. Clique de novo para reativar. | A tarefa, as consultas visuais e as respostas continuam. |
| Ler a resposta sem ouvi-la | Diga “Pare de falar as respostas” ou desmarque **Falar respostas**. | O microfone continua ouvindo. |
| Interromper só a tarefa | Diga “Cancelar” com o microfone ativo. | A escuta continua se **Voz contínua** estiver ligada. |
| Interromper a tarefa e a escuta | Pressione **F9** ou clique em **Parar**. | A barra fica disponível para iniciar outra conversa. |

Para trocar o pedido, fale novamente. Ações já executadas permanecem. Consulte [exemplos de comandos](LEIA-ME.md#comandos-para-experimentar).

## Requisitos e login

Use Windows 10 x64 (build 19041 ou superior) ou Windows 11 x64, internet, microfone e uma conta com acesso ao Codex e à voz em tempo real. O executável já inclui o .NET 10. O uso de voz e análise visual pode consumir os limites da conta.

| Se a barra mostrar… | Clique em **Configurar** e siga estes passos |
| --- | --- |
| **Instalar Codex** | Escolha **Baixar Codex**, instale o [Codex para Windows](https://openai.com/codex/), abra-o e clique em **Verificar de novo**. |
| **Entrar na conta** | Clique em **Entrar com o ChatGPT** e conclua no navegador. Volte ao Brisa e aguarde a confirmação. |
| **Ajustar Codex** | Corrija ou remova o caminho personalizado conforme as instruções abaixo. |
| **Preparar voz** | Clique em **Abrir página da Microsoft**, instale o [WebView2 Runtime Evergreen](https://developer.microsoft.com/microsoft-edge/webview2/) e verifique novamente. |
| **Microfone** | Use **Abrir permissões do microfone** e permita o acesso para aplicativos da área de trabalho. |
| **Verificar conta** | Abra ou atualize o Codex e escolha **Tentar novamente**. |

**Se o botão “Ver instruções” trouxe você aqui**, o Brisa recebeu um caminho inválido. No menu Iniciar do Windows, procure *Editar as variáveis de ambiente da sua conta*. Localize `BRISA_CODEX_EXE` nas variáveis do usuário. Para voltar à busca automática, remova somente essa variável. Se preferir configurá-la, informe o caminho completo do arquivo oficial `codex.exe`, incluindo o nome do arquivo. Feche o Brisa pelo **×** e abra-o de novo.

O Brisa reconhece instalações compatíveis do aplicativo Codex, inclusive da Microsoft Store. Se você já conversa no ChatGPT ou no Codex e ainda vê um pedido de conexão, veja [como conferir a conta usada pelo Brisa](LEIA-ME.md#se-o-codex-já-está-instalado).

<details>
<summary>Ver as três telas de configuração</summary>

Imagens da versão 1.0.4 geradas em testes do Windows com contas simuladas.

**1. Instalar o Codex**

![O botão Baixar Codex abre a página oficial](https://raw.githubusercontent.com/mignoni/brisa/main/docs/imagens/instalar.png)

**2. Entrar na conta**

![O botão Entrar com o ChatGPT inicia a conexão pelo navegador](https://raw.githubusercontent.com/mignoni/brisa/main/docs/imagens/entrar.png)

**3. Começar a falar**

![ChatGPT conectado, opções de voz, Avançadas e botão Iniciar](https://raw.githubusercontent.com/mignoni/brisa/main/docs/imagens/conectado.png)

</details>

## Segurança e suporte

O EXE é distribuído sem assinatura digital. O Windows pode exibir um alerta do SmartScreen. Veja [como conferir o arquivo](LEIA-ME.md#como-conferir-o-arquivo) antes de abrir. Mantenha as proteções do Windows ativadas.

Evite pagamentos, exclusão de arquivos, senhas e envio de mensagens. A IA pode interpretar mal uma tela ou seguir instruções maliciosas visíveis nela. Para compartilhar um problema, [abra uma issue](https://github.com/mignoni/brisa/issues) com a versão do Brisa, a mensagem de erro e um exemplo sem dados pessoais.

Código sob a [licença Apache 2.0](LICENSE). O acesso ao Codex segue os termos do serviço.
