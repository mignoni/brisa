# Brisa

Assistente experimental para Windows 10 e 11 x64. Faça um pedido em português por texto ou pelo ditado do Windows. O Brisa usa o Codex CLI para analisar o monitor principal e indicar onde clicar ou propor uma ação por vez.

**Só orientar** vem ativado. No modo de controle, revise cada proposta e pressione **F8** para executá-la. **F9** interrompe a sessão sem desfazer ações anteriores.

## Compilar e experimentar

1. No Windows com .NET Framework 4.8, execute `compilar.cmd` no Prompt de Comando, dentro da pasta do projeto. O script compila o programa e executa os testes locais.
2. Abra `Brisa.exe` como usuário comum e escolha **Testar guia** para experimentar a sobreposição sem enviar dados.
3. Para usar IA, instale o [Codex CLI](https://developers.openai.com/codex/cli/) no Windows e entre com o ChatGPT. Clique em **Verificar** para testar a análise de uma imagem de exemplo. O uso depende do seu plano.
4. Consulte o [guia de uso e privacidade](LEIA-ME.md) antes de iniciar uma sessão.

## Segurança e estado do projeto

Ao iniciar uma tarefa, o Brisa envia ao Codex o pedido, as ações anteriores e uma imagem de todo o monitor principal em cada etapa. Feche informações sensíveis antes de começar. Use apenas em tarefas de baixo risco. Se a tela mudar, cancele a ação.

A compilação com Mono e os testes de lógica passaram. A validação completa em Windows e a análise visual com uma sessão autenticada ainda estão pendentes. O projeto é independente e não é um produto oficial da OpenAI.

## Licença

[Apache License 2.0](LICENSE). A licença cobre o código do projeto. O acesso ao Codex está sujeito aos termos do serviço.
