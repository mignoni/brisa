# Desenvolvimento do Brisa

Para instalar ou usar o aplicativo, consulte o [guia de uso](LEIA-ME.md). Este documento descreve a compilação, os testes e a distribuição para Windows x64.

## Compilar e testar localmente

Use o PowerShell no Windows com Git, SDK .NET 10 e WebView2 Runtime. A primeira compilação restaura pacotes do NuGet. O teste de interface precisa de uma sessão gráfica interativa. Use uma área de trabalho de teste sem documentos pessoais e não troque o foco enquanto ele roda.

```powershell
git clone https://github.com/mignoni/brisa.git
Set-Location brisa
.\compilar.cmd
.\Tests.exe --notepad
.\Tests.exe --auto
.\Tests.exe --voice
```

O script publica `Brisa.exe` e `Tests.exe` e executa os testes de lógica. Abra `Brisa.exe` para um teste manual.

| Teste | Cobertura |
| --- | --- |
| `Tests.exe` | Reconhecimento de comandos e login, validação de propostas, coordenadas e detecção de mudança de imagem. |
| `--notepad` | Abre o Bloco de Notas, insere uma amostra e confere o texto. |
| `--auto` | Barra, estados de conexão simulados, detalhes opcionais, foco, cancelamento e ações diretas de acessibilidade. |
| `--voice` | Eventos simulados do Codex e chamada WebRTC local com áudio de teste. Confere o envio do microfone antes e depois do mudo. |

Esses testes não validam o login real, a permissão de voz da conta, o microfone físico ou o desempenho da GPU do usuário. Antes de uma publicação, teste também com duas telas, escalas de exibição diferentes, captura isolada e mudança de foco. Verifique se F9 interrompe a tarefa inclusive no mudo. Use apenas dados fictícios.

## Como uma tarefa passa pelo aplicativo

1. **Conexão.** O Brisa procura o executável configurado, instalações no PATH, locais do npm e do usuário e o aplicativo Codex, inclusive da Microsoft Store. Consulta o tipo de login e a presença do WebView2. O aplicativo não lê arquivos de credenciais.
2. **Voz.** O Codex negocia a chamada WebRTC. O Brisa tenta o protocolo v3 e pode tentar v1 quando a versão ou o modelo for incompatível. A transcrição parcial pode interromper a tarefa atual e antecipar a consulta à acessibilidade. A frase final determina a nova tarefa.
3. **Decisão local.** Comandos independentes reconhecidos podem dispensar a consulta visual. Para indicar um controle pelo nome, o Brisa tenta encontrar uma correspondência visível e única.
4. **Planejamento.** Um processo de Codex App Server separado da voz atende consultas em conversas efêmeras. A proposta estruturada pode ser executada enquanto o turno termina. Até quatro ações de acessibilidade podem formar um lote. Cliques por posição, atalhos e mudanças de aplicativo exigem nova observação. O modo de compatibilidade usa `codex exec` por etapa.
5. **Execução.** O Brisa verifica foco, identidade e posição dos controles antes de agir. Pode preencher campos vazios, focar, selecionar, marcar, expandir ou acionar controles. Se um alvo ficar indisponível, descarta a fila e pode refazer o plano até duas vezes.
6. **Captura.** Windows Graphics Capture e Direct3D 11 ajustam a imagem até 1600 pixels no lado maior. A CPU codifica o JPEG. A captura de monitor pode recorrer a GDI. Falhas de captura isolada interrompem a tarefa sem ampliar a área enviada.

### Decisão por ferramentas

A sessão autenticada do Codex recebe um esquema de `brisa_plan` específico para a tarefa. A fala atual delimita as ferramentas disponíveis. O modelo propõe a operação e seus parâmetros. O executor em C# verifica a proposta antes de agir. O Codex não recebe permissão de shell ou acesso direto de escrita.

- Downloads e Excel usam entradas de texto sem JPEG. Somente a confirmação local consome a prévia de Downloads. Se a sessão persistente estiver indisponível, essas ferramentas param sem recorrer a cliques.
- Na interface, o modelo pode usar até quatro controles por lote. O próximo turno recebe o histórico e novos IDs. Uma solicitação de visão, o modo de compatibilidade ou um controle indisponível permite seguir pelo caminho visual. As amostras locais para detectar mudança de tela continuam ativas.
- `Tests.exe` usa um servidor Codex simulado e arquivos temporários para verificar o esquema permitido, a ausência de imagem, conflitos de arquivos, cancelamento e soma por grupo. `--auto` cobre a seleção de um campo pelo modelo simulado e a conclusão após o preenchimento. O Excel real e a conta do usuário exigem teste manual. Veja [o roteiro](LEIA-ME.md#ferramentas-do-codex).

### Navegadores e ferramentas locais da versão 2.0

O Chrome, Edge, Firefox, Opera e Brave são identificados pelo processo em primeiro plano. O Brisa usa UI Automation também fora do navegador. Não há leitura do HTML, controle por extensão ou ativação de portas de depuração. A consulta em lote usa CacheRequest. O mapa registra capacidades e foco. As propriedades atuais são verificadas novamente antes de cada ação.

O planejador pode chamar `brisa_read` até três vezes por turno de leitura. O executor limita as amostras a 12 × 8 células, textos visíveis de até 1.600 caracteres ou seleções de até dez itens. A resposta de `brisa_plan` confirma apenas uma proposta. Os resultados de execução são incluídos no histórico seguinte como `verified` ou `sent_check_result`. Eventos sinalizam quando consultar a interface novamente e não provam conclusão. O classificador local por vizinhos usa frases de exemplo para escolher a ordem de observação, sem autorizar operações.

O teste de navegador no Windows executa a página de exemplo com dados sintéticos em perfil temporário, verifica o preenchimento, a proteção de senha e o resultado de duas linhas após a consulta. Os testes MCP usam um transporte simulado. O OCR registra indisponibilidade se o Windows não tiver um reconhecedor. A dica de métricas da barra mostra o tempo entre ações quando aplicável. O contador de imagens mede as entradas visuais de planejamento, não as amostras de tela locais.

## Arquivos principais

| Arquivo | Responsabilidade |
| --- | --- |
| [LocalTools.cs](LocalTools.cs), [Workspace.cs](Workspace.cs) | Comandos locais, busca, janelas e abas. |
| [WindowEvents.cs](WindowEvents.cs), [Intent.cs](Intent.cs) | Eventos e escolha da primeira observação. |
| [Documents.cs](Documents.cs), [Vision.cs](Vision.cs) | Documentos, área de transferência, Office e OCR. |
| [Routines.cs](Routines.cs), [LocalMcp.cs](LocalMcp.cs) | Rotinas com comandos permitidos e consulta local opcional. |
| [Decision.cs](Decision.cs) | Ferramentas permitidas por pedido e validação da escolha. |
| [Downloads.cs](Downloads.cs) | Prévia, classificação e movimentação sem sobrescrever. |
| [Sales.cs](Sales.cs) | Integração com Excel, agrupamento e gráficos. |
| [Planner.cs](Planner.cs) | Sessão de planejamento, propostas estruturadas e compatibilidade. |
| [ControlsMap.cs](ControlsMap.cs) | Controle e verificação de elementos do Windows. |
| [Capture.cs](Capture.cs) | Captura de janela e monitor com Direct3D. |
| [App.cs](App.cs) | Interface, marcadores e cancelamento. |
| [Brain.cs](Brain.cs) | Login, integração com Codex, esquema e validação das ações. |
| [Voice.cs](Voice.cs) | Comandos de voz para preferências e controle da sessão. |
| [CodexAudio.cs](CodexAudio.cs) | Sinalização e eventos do Codex Realtime. |
| [FloatingBar.cs](FloatingBar.cs) | Barra flutuante, botão do microfone e resposta mais recente. |
| [WebAudio.cs](WebAudio.cs) e [Realtime.html](Realtime.html) | Microfone, áudio de saída e WebRTC via WebView2. |
| [Auto.cs](Auto.cs) | Validação e execução de ações automáticas. |
| [Hybrid.cs](Hybrid.cs) | Atalhos locais, UI Automation, seleção de imagens e monitoramento de mudanças. |
| [Desktop.cs](Desktop.cs) | Captura, coordenadas, verificação de foco e entrada do Windows. |
| [Tests.cs](Tests.cs) | Testes de autenticação simulada, validação, coordenadas e estrutura nativa x64. |
| [Connection.cs](Connection.cs) | Verificação da conta e orientações de configuração. |
| [Note.cs](Note.cs) | Abertura e validação de uma nova nota vazia. |

## Diagnosticar lentidão

Passe o ponteiro sobre o nome na barra após um pedido. Compare o tempo até a primeira ação, o total de ações, as consultas ao planejador e a espera acumulada. A medição começa após a transcrição e o total pode incluir a narração ou a indicação visual. Para comparar versões, mantenha o mesmo aplicativo, pedido, monitor e tipo de captura.

A cada consulta visual, o Brisa pode enviar nomes de até 64 controles. Durante a análise, compara amostras locais de 80 × 45 pixels a cada 250 ms. Antes de clicar, confere a região do alvo. Após uma ação, procura imagens estáveis com intervalos de pelo menos 80 ms. Se 14 amostras permanecerem idênticas à imagem enviada, interrompe a tarefa para evitar repetições. Animações e cursores podem afetar a comparação.

## Empacotar e publicar

Para conferir o pacote local, execute `.\build.ps1 -Version 2.0.0` no PowerShell. Substitua o número pela versão desejada. O script verifica a versão gravada no EXE e gera o executável avulso, o ZIP e `SHA256SUMS.txt` em `dist\2.0.0\`. O ZIP inclui o EXE, README, guia de uso e licença.

O [workflow Windows x64](.github/workflows/windows.yml) compila, testa e verifica hashes e a igualdade dos dois executáveis. Pushes em `main`, pull requests para essa branch e execuções manuais sem tag geram artefatos de teste por 14 dias. Builds sem tag usam `0.0.0`. As prévias da interface em `dist/0.0.0` usam estados simulados da conta.

Para publicar, revise a compilação da `main` e confirme a versão inédita com os mantenedores. Confira os números em [Brisa.csproj](Brisa.csproj), [compilar.cmd](compilar.cmd) e os links do README. O exemplo abaixo solicita uma versão numérica sem o prefixo `v`.

```powershell
git switch main
git pull --ff-only
$versao = Read-Host "Versão inédita no formato X.Y.Z"
if ($versao -notmatch '^\d+\.\d+\.\d+$') { throw "Versão inválida" }
git tag -a "v$versao" -m "Brisa $versao"
if ($LASTEXITCODE -ne 0) { throw "Não foi possível criar a tag" }
git push origin "refs/tags/v$versao"
```

O envio da tag inicia a publicação. Somente a etapa de release recebe permissão de escrita. Tags `v0.*` geram pré-lançamentos. Confira os três arquivos no [GitHub Releases](https://github.com/mignoni/brisa/releases) e atualize os links de download após a publicação. Preserve os binários de versões anteriores.

## Enviar uma contribuição

Descreva o problema, as mudanças e os testes feitos no Windows. Para falhas, inclua as versões do Windows, do Brisa e do Codex, além dos passos para reproduzir. Remova dados pessoais de capturas e registros. Nunca compartilhe tokens, códigos de login ou arquivos de autenticação. O projeto usa a [licença Apache 2.0](LICENSE).
