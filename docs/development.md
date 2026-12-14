# CapParse — Development Guide

## 1. Objetivo

Este documento define como o CapParse deve ser desenvolvido.

Ele complementa:

- `product.md` — o que o produto é;
- `ui.md` — como o produto deve se comportar e parecer;
- `architecture.md` — como o sistema deve ser estruturado.

Este documento define:

- como dividir o desenvolvimento;
- como o agente de desenvolvimento deve trabalhar;
- como controlar o escopo;
- como validar cada etapa;
- quando fazer commits;
- como lidar com decisões arquiteturais;
- como evitar complexidade desnecessária.

Para o estado atual do projeto (milestones, releases, evidências e próximo passo), leia a seção 50 — Estado atual do projeto (continuidade entre sessões).

---

# 2. Princípio central

O CapParse deve ser desenvolvido de forma incremental.

Não tentar implementar toda a aplicação de uma vez.

Cada milestone deve:

1. possuir um objetivo pequeno;
2. possuir escopo explícito;
3. possuir critérios de aceite;
4. produzir uma alteração verificável;
5. compilar;
6. passar pelos testes aplicáveis;
7. terminar em um estado funcional;
8. ser registrado em Git.

Um milestone concluído é um checkpoint.

---

# 3. Agente de desenvolvimento

O agente principal de desenvolvimento será utilizado para implementar o projeto (ex.: OpenCode, Pi).

O agente deve atuar como um desenvolvedor supervisionado.

Ele pode:

- analisar o código;
- propor implementação;
- escrever código;
- criar testes;
- executar build;
- executar testes;
- corrigir problemas relacionados ao milestone;
- preparar commits.

Ele não deve assumir decisões de produto que não foram definidas.

---

# 4. Regra de escopo

A regra mais importante:

> Implementar somente o que pertence ao milestone atual.

Se o agente encontrar algo interessante fora do escopo, ele deve:

1. registrar a observação;
2. não implementar;
3. continuar o milestone atual.

Exemplo:

Durante a implementação do OCR, o agente percebe que seria interessante adicionar tradução automática.

A resposta correta é:

```text
Não implementar.

Registrar como possível melhoria futura.
Continuar o milestone atual.
```

---

# 5. Não inventar requisitos

O agente não deve inventar:

- funcionalidades;
- telas;
- configurações;
- comportamentos;
- APIs;
- integrações;
- dependências;
- abstrações;
- sistemas de persistência.

Se um comportamento não estiver definido e for necessário para continuar, o agente deve parar e solicitar uma decisão.

Quando houver uma decisão razoavelmente óbvia e de baixo impacto, o agente pode escolher a opção mais simples, desde que documente a decisão.

---

# 6. YAGNI

Aplicar YAGNI:

**You Aren't Gonna Need It.**

Não implementar algo apenas porque:

- pode ser útil no futuro;
- talvez seja necessário;
- seria mais "profissional";
- outras aplicações fazem isso;
- facilita uma hipotética expansão;
- parece arquiteturalmente elegante.

Implementar quando existir uma necessidade real.

---

# 7. KISS

Preferir:

```text
solução simples que funciona
```

a:

```text
solução genérica que talvez funcione para muitos casos futuros
```

Código pequeno e claro é preferível a uma abstração sofisticada.

---

# 8. Dependências

Antes de adicionar uma dependência externa, verificar:

1. O .NET já resolve isso?
2. O WPF já resolve isso?
3. O Windows fornece uma API nativa?
4. Uma implementação pequena seria suficiente?
5. A dependência é realmente necessária para o milestone?

Se a resposta for não, não adicionar.

Toda nova dependência deve ter justificativa técnica.

---

# 9. Abstrações

Interfaces e abstrações devem possuir uma razão concreta.

Uma interface é justificável quando:

- existem múltiplas implementações;
- uma implementação precisa ser substituível;
- existe uma fronteira de plataforma;
- melhora significativamente a testabilidade.

Não criar interfaces para todas as classes.

Evitar:

```text
IFoo
Foo
IFooFactory
FooFactory
IFooProvider
FooProvider
```

quando uma classe simples resolver o problema.

---

# 10. Antes de codificar

Antes de modificar o código, o agente deve:

1. ler os documentos relevantes;
2. inspecionar o estado atual do projeto;
3. entender a implementação existente;
4. identificar arquivos afetados;
5. verificar se existe código semelhante;
6. propor a abordagem mais simples.

Para mudanças pequenas, não é necessário produzir uma especificação longa.

Para mudanças arquiteturalmente relevantes, explicar:

- o que será alterado;
- por quê;
- quais arquivos serão afetados;
- quais consequências existem.

---

# 11. Alterações arquiteturais

Uma alteração arquitetural relevante deve ser comunicada antes da implementação.

Exemplos:

- adicionar um novo projeto;
- introduzir uma nova camada;
- substituir uma biblioteca;
- adicionar um framework;
- mudar o modelo de OCR;
- alterar a estratégia de captura;
- adicionar um container de DI;
- criar um sistema de plugins;
- mudar o fluxo principal da aplicação.

Não realizar esse tipo de mudança silenciosamente.

---

# 12. Milestones

O desenvolvimento deve ser dividido em milestones pequenos.

A ordem inicial recomendada é:

```text
M0 — Repository Foundation
M1 — WPF Application Shell
M2 — Tray Integration
M3 — Global Hotkey
M4 — Monitor Discovery and Capture
M5 — Freeze-Frame Selection Overlay
M6 — Image Crop Pipeline
M7 — OCR Engine
M8 — Processing / Loading UX
M9 — Action Selector
M10 — Generate Text
M11 — Copy Image
M12 — Save Image
M13 — Settings
M14 — UX Polish
M15 — V0.1 Validation
```

A ordem pode mudar se uma dependência técnica justificar isso.

O escopo de um milestone não deve crescer durante sua implementação sem decisão explícita.

---

# 13. M0 — Repository Foundation

## Objetivo

Criar a estrutura mínima do projeto.

## Deve conter

```text
CapParse/
├── src/
├── tests/
├── docs/
├── assets/
├── .github/
├── .gitignore
├── LICENSE
├── README.md
└── CapParse.sln
```

Projetos:

```text
src/CapParse
tests/CapParse.Tests
```

## Critérios de aceite

- solução abre corretamente;
- aplicação compila;
- projeto de testes compila;
- testes podem ser executados;
- Git está configurado;
- documentos principais estão presentes.

---

# 14. M1 — WPF Application Shell

## Objetivo

Criar a aplicação WPF mínima.

## Deve funcionar

- aplicação inicia;
- aplicação encerra corretamente;
- janela principal ou shell existe;
- configuração básica de aplicação está correta;
- aplicação não apresenta erros durante inicialização.

A interface final ainda não precisa estar implementada.

## Não implementar

- captura;
- OCR;
- tray;
- hotkey;
- settings completos.

---

# 15. M2 — Tray Integration

## Objetivo

Manter o CapParse disponível na área de notificação.

## Deve funcionar

- ícone no tray;
- clique direito;
- menu:
  - Capture
  - Settings
  - Exit;
- Exit encerra corretamente;
- double-click esquerdo pode disparar um placeholder para `StartCapture()`.

## Critério principal

O CapParse deve poder permanecer em execução sem manter uma janela principal aberta na frente do usuário.

---

# 16. M3 — Global Hotkey

## Objetivo

Adicionar hotkey global.

Padrão:

```text
Ctrl + Shift + X
```

## Deve funcionar

- hotkey funciona fora da aplicação;
- hotkey chama `StartCapture()`;
- hotkey pode ser posteriormente substituído por configuração;
- conflito ou registro inválido deve ser tratado.

Nesta etapa, `StartCapture()` pode executar somente um comportamento temporário.

Não implementar captura real ainda se isso não fizer parte do milestone.

---

# 17. M4 — Monitor Discovery and Capture

## Objetivo

Implementar captura do desktop.

## Deve funcionar

- detectar todos os monitores;
- obter posição;
- obter tamanho;
- considerar DPI;
- capturar cada monitor;
- trabalhar com desktop virtual;
- suportar coordenadas negativas.

## Critério

As imagens capturadas devem corresponder visualmente ao conteúdo real dos monitores.

---

# 18. M5 — Freeze-Frame Selection Overlay

## Objetivo

Criar a experiência principal de seleção.

Fluxo:

```text
StartCapture()
      ↓
Capture
      ↓
Freeze
      ↓
Overlay
      ↓
Select
      ↓
Confirm / ESC
```

## Deve funcionar

- imagem congelada;
- dim;
- cursor de seleção;
- retângulo de seleção;
- múltiplos monitores;
- DPI diferente;
- ESC cancela;
- seleção inválida é rejeitada;
- overlays são fechados corretamente.

---

# 19. M6 — Image Crop Pipeline

## Objetivo

Transformar a seleção em uma imagem final.

## Deve funcionar

```text
Selected Rectangle
        ↓
Physical Coordinates
        ↓
Crop
        ↓
ImageData
```

A imagem deve ser mantida em memória.

Não salvar automaticamente.

## Testes

Testar especialmente:

- coordenadas;
- dimensões;
- seleção pequena;
- seleção grande;
- coordenadas negativas;
- limites da imagem.

---

# 20. M7 — OCR Engine

## Objetivo

Integrar:

- RapidOcrNet;
- PP-OCRv6 Small;
- ONNX Runtime.

Implementar:

```text
IOcrEngine
RapidOcrEngine
OcrResult
OcrBlock
OcrOptions
```

## Deve funcionar

Uma imagem capturada pode ser enviada ao OCR e produzir um `OcrResult`.

## Critério principal

O OCR deve funcionar localmente sem internet.

---

# 21. M8 — Processing / Loading UX

## Objetivo

Integrar OCR ao fluxo visual.

Após a seleção:

```text
Capture
   ↓
Preparing
   ↓
Recognizing
   ↓
Result
```

A UI não deve congelar durante o processamento.

Erros devem ser apresentados ao usuário.

---

# 22. M9 — Action Selector (entregue como a view de resultado na janela principal — ver §50.4)

## Objetivo

Após o OCR, apresentar:

```text
Generate Text
Copy Image
Save Image
```

O usuário deve escolher explicitamente o que deseja fazer.

Não executar automaticamente uma ação que o usuário não solicitou.

---

# 23. M10 — Generate Text

## Objetivo

Exibir o resultado do OCR.

A janela deve:

- mostrar texto;
- permitir seleção;
- permitir edição;
- possuir Copy;
- possuir Close.

Não copiar automaticamente o texto.

---

# 24. M11 — Copy Image

**Status: concluído e publicado** (commit `3bed7be`, em `main` no GitHub; ainda não incluído na release `v0.1.0-beta.1`).

## Objetivo

Copiar a região capturada para o clipboard.

## Critérios

- imagem disponível imediatamente para paste;
- nenhuma gravação temporária desnecessária;
- feedback de sucesso;
- erro tratado de maneira amigável.

Implementação: `CropImageCopier` + `WpfImageClipboard` (DIB em memória, tag de DPI efetivo do monitor da seleção), botão "Copiar imagem" na janela principal, 8 testes automatizados com fake de clipboard.

---

# 25. M12 — Save Image

**Status: concluído e publicado** (commit `1edd9f1` em `main` no GitHub; validação manual do diálogo registrada em `6401b4b`; ainda não incluído na release `v0.1.0-beta.1`).

## Objetivo

Salvar a captura usando o diálogo padrão do Windows.

## Critérios

- usuário escolhe caminho;
- usuário escolhe nome;
- imagem é salva corretamente;
- cancelamento não é tratado como erro;
- erro de gravação é apresentado de maneira amigável.

Implementação: `CropImageSaver` + `WpfCropImageSaveDialog` (diálogo padrão `Microsoft.Win32.SaveFileDialog`, PNG com tag de DPI, nome sugerido único, pasta Imagens como diretório padrão), botão "Salvar imagem" na janela principal, 19 testes automatizados com fake do diálogo.

---

# 26. M13 — Settings

**Status: concluído, com correção** (commits `feat: add application settings` e `fix: repair settings hotkey capture`, locais em `main` sobre `6401b4b`; 326/326 testes em Debug e Release; fluxo de gravação do atalho validado em runtime no Windows via harness que dirige a `SettingsWindow` real; restam como validação manual do usuário o clique físico no menu do tray e teclas físicas com modificadores).

## Objetivo

Criar a tela mínima de configurações.

Inicialmente:

```text
Capture Hotkey
```

## Deve funcionar

- visualizar hotkey atual;
- alterar;
- cancelar alteração;
- salvar;
- validar;
- restaurar padrão se necessário.

Não adicionar outras configurações sem necessidade.

## Implementação (M13)

- `SettingsWindow` (janela própria, pt-BR, aberta pelo menu do tray "Configurações"): mostra o atalho ativo, grava uma nova combinação (tecla pressionada; `Esc` cancela; combinações inválidas são rejeitadas com mensagem), confirma com Salvar/Cancelar, e oferece "Restaurar padrão".
- Validação: letra, número ou F1–F24 + pelo menos um de Ctrl/Alt/Windows.
- A interpretação da entrada de teclado (tecla/tecla de sistema/modificadores → decisão) está isolada em `Configuration/HotkeyInput`, testável sem janela; a janela só aplica a decisão aos estados da interface.
- Persistência: `%LOCALAPPDATA%\CapParse\settings.json` (JSON mínimo, escrita atômica). Arquivo ausente/inválido → padrões; leitura nunca lança e nunca modifica o arquivo; falha de gravação não encerra a aplicação.
- Integração: o atalho é registrado no startup a partir da configuração; ao alterar, o app tenta registrar a nova combinação e, em conflito, recupera na ordem anterior ativo → padrão (`HotkeyRecovery`), persistindo apenas quando a combinação escolhida realmente ficou ativa.
- Testes: 98 novos no M13 (validação, exibição, interpretação da entrada `HotkeyInput`, recuperação, persistência/leitura inválida).

## Correção (M13)

- **Captura de teclas inexistente:** o handler `PreviewKeyDown` da `SettingsWindow` nunca foi ligado ao alvo de gravação (ausente no XAML), então nenhuma tecla era capturada — defeito funcional confirmado pelo usuário. Correção: ligar o handler no XAML; o foco já estava correto (confirmado em runtime: `Keyboard.FocusedElement` = alvo após o clique).
- **Códigos de tecla virtual das F-keys:** a validação original usava valores de scan code (0x3B–0x44/0x5D–0x68) em vez dos VK do Win32 (F1–F24 = 0x70–0x87); F7–F12 não possuem colisão com letras. Corrigido: letras, dígitos e F1–F24 são todas aceitas.

---

# 27. M14 — UX Polish

**Status: implementado localmente (commits M14 sobre `e3560cc`), validação manual concluída pelo usuário (interface, primeira execução, feedbacks de cópia e fluxos funcionais); resta a publicação.**

## Objetivo

Consolidar a experiência e a qualidade do V0.1: interface principal, primeira execução (apresentação curta e não obrigatória), refinamento da experiência e consolidação do tratamento de erros.

Verificar:

- erros de captura;
- erros de OCR;
- erro de clipboard;
- erro de gravação;
- fechamento durante processamento;
- múltiplas capturas simultâneas;
- overlays residuais;
- recursos não liberados;
- UI travando;
- DPI;
- múltiplos monitores.

Corrigir somente problemas relacionados ao V0.1.

Não utilizar esse milestone para adicionar novas funcionalidades.

## Implementação (M14)

- **Construção assíncrona da sessão de overlay** (`FrozenOverlaySession`): os bombeamentos síncronos do Dispatcher do construtor (`Dispatcher.PushFrame` + `DispatcherTimer` de 2 s em `PumpDispatcher`/`PumpUntilFirstRender`/`PlaceOnMonitor`) foram substituídos por passes assíncronos — `CreateAsync` + `PumpDispatcherAsync` (um `InvokeAsync` em prioridade Background + limite de 2 s) e `WaitForFirstRenderAsync` (`ContentRendered` disputando com `Task.Delay` de 2 s). A UI thread nunca é bloqueada durante a construção: entrada, hotkey e encerramento continuam sendo processados entre as etapas. Análise de reentrância: um segundo gatilho de captura atinge a guarda `_captureInFlight`; um `Sair` no meio da construção é detectado pela guarda `HasShutdownStarted` nos passes, que abortam a construção — esta fecha as janelas já criadas e executa o callback de fechamento (a guarda é sempre resetada); um `Esc` durante a construção é adiado e aplicado exatamente uma vez ao final (`_closeRequested` + guarda `_closed`). O callback de fechamento dispara no máximo uma vez.
- **Apresentação de primeira execução** (`ui.md` §23): `FirstRunWindow` — curta, não obrigatória e dispensável (um botão "Começar"; o botão de fechar da janela também a dispensa), exibida somente na primeira execução. O estado é persistido em `settings.json` (`FirstRunPresented`); arquivo ausente ou legado (sem a propriedade) é lido como primeira execução.
- **Indicador de carregamento** (`ui.md` §9): `ProgressBar` indeterminada na janela principal, visível somente na fase `Processing` (ao lado do status "Reconhecendo a região selecionada…").
- **Diálogo de erro de captura com retry** (`ui.md` §16): `OKCancel` — OK reinicia a captura, Cancelar mantém o app ocioso. O WPF não oferece botão "Tentar novamente"; o texto do diálogo orienta ("Pressione OK para tentar novamente").
- **Guards de encerramento** em `RecognizeCropAsync`: não inicia reconhecimento nem mostra diálogo de erro se o Dispatcher já estiver encerrando (fluxo `Sair` durante processamento, incluindo o cleanup final da sessão).
- Testes: suíte 326 → 331 — 2 testes novos dos passes assíncronos (`PumpDispatcherAsync` em dispatcher vivo; `WaitForFirstRenderAsync` limitado a timeout), 3 testes novos da flag de primeira execução (round-trip, arquivo legado, arquivo corrompido) e o teste de vazamento de janelas atualizado para dirigir a construção assíncrona em thread STA.
- Diagnósticos `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` **mantidos** (o fix do black-flash continua sem validação manual registrada; a remoção exige justificativa documentada e autorização).
- **Ajuste de layout (validação manual do M14):** os feedbacks de cópia da janela principal ("Texto copiado!"/"Imagem copiada!"/"Imagem salva!" e o do histórico) estavam em fluxo horizontal centralizado — ao aparecer, esticavam o `StackPanel` e deslocavam todos os botões. Correção (somente XAML): cada feedback passa a ocupar um slot fixo de 110px (mais largo que a mensagem mais longa) **abaixo do seu botão**, em colunas de `Grid` — a aparência/desaparição das mensagens não altera largura nem posição dos botões. A `FirstRunWindow` foi ampliada de 440×260 para 520×300 (margens 20→28, espaçamento entre parágrafos 10→12, botão "Começar" 130×32) para o conteúdo respirar. Validado geometricamente via UIAutomation (bounding boxes dos controles nas duas janelas) + screenshots; o estado com mensagens visíveis e o fluxo de captura seguem como validação manual do usuário.
- Atalhos pós-seleção (`ui.md` §22) **não implementados**: as combinações propostas não são definitivas (validação ergonômica e de conflitos pendente).

---

# 28. M15 — V0.1 Validation

## Objetivo

Validar o produto completo.

Checklist mínimo — a origem da validação está entre parênteses. "usuário" = validação manual informada pelo usuário na sessão M15 (o agente não a executou); "agente" = evidência de comando nesta sessão (ver §50.5).

### Captura

- [x] hotkey funciona (usuário);
- [x] tray double-click funciona (usuário);
- [x] Capture do tray funciona (usuário);
- [x] ESC cancela (usuário);
- [x] seleção funciona (usuário);
- [x] múltiplos monitores funcionam (usuário — nos monitores disponíveis, com escalas diferentes);
- [x] DPI diferente funciona (usuário — monitores com escalas diferentes).

### OCR

- [x] OCR local funciona (usuário — modo avião);
- [x] português funciona (usuário);
- [x] inglês funciona (agente — M16-2: 2 smoke tests automatizados com o modelo real em imagens sintéticas em inglês, `OcrSmokeTests`; a validação manual do aplicativo pelo usuário permanece opcional e não foi realizada);
- [x] texto simples funciona (usuário);
- [x] OCR não bloqueia a UI (usuário — fluxo completo responsivo durante o reconhecimento; indicador de processamento validado no M14).

### Ações

- [x] Generate Text funciona (usuário);
- [x] Copy Image funciona (usuário — colado no Paint);
- [x] Save Image funciona (usuário).

### Aplicação

- [x] Settings funciona (usuário — atalho alterado, programa reiniciado, persistência confirmada);
- [x] Exit funciona (usuário — incluindo saída durante OCR em andamento);
- [x] erros de OCR são tratados (usuário — M16-3: no pacote beta.2 extraído, pasta `models/` renomeada → o aplicativo abriu e iniciou a captura, exibiu uma mensagem informando que não era possível capturar, sem travar nem encerrar; após fechar o app, restaurar a pasta e reabrir, a captura voltou a funcionar. O texto exato da mensagem não foi registrado; o retry dentro da mesma sessão — próxima captura após a falha, sem reiniciar — é coberto apenas pelo teste automatizado `OcrCoordinatorTests.InitializationFailure_LeavesTheCoordinatorUsable`);
- [ ] erros de captura são tratados (sem gatilho reproduzível confirmado — o caminho foi inspecionado por código na M16-4; risco residual documentado em §50.7);
- [x] não há dependência de internet (usuário — modo avião);
- [x] aplicação pode permanecer no tray (usuário);
- [x] não existem janelas residuais (usuário — ausência de flash preto e de janelas residuais confirmada);
- [x] build Release funciona (agente — §50.5).

### Itens da validação manual informada pelo usuário (sessão M15)

Todos reportados como OK:

- Interface e captura: hotkey + captura completa; ausência de flash preto e de janelas residuais; `Esc` durante a seleção; Capturar/Configurações/Sair no tray; duplo clique no ícone do tray.
- Funcionalidades: copiar a imagem e colá-la no Paint; alterar a hotkey, reiniciar o programa e confirmar a persistência; sair durante um OCR em andamento.
- Confiabilidade: captura, OCR, cópia e salvamento em modo avião; múltiplos monitores com escalas diferentes (se disponíveis); fallback quando a hotkey já está ocupada.

---

# 29. Critérios de aceite

Todo milestone deve possuir critérios objetivos.

Evitar critérios como:

```text
"funciona bem"
```

Preferir:

```text
"pressionar Ctrl + Shift + X inicia a seleção"
```

ou:

```text
"uma seleção de 500×300 pixels produz uma imagem de 500×300 pixels"
```

ou:

```text
"ESC fecha todos os overlays sem deixar janelas abertas"
```

---

# 30. Testes

Antes de concluir um milestone:

1. executar build;
2. executar testes;
3. verificar warnings relevantes;
4. executar manualmente o comportamento quando necessário.

Comandos esperados:

```powershell
dotnet build
dotnet test
```

Para validação final:

```powershell
dotnet build -c Release
dotnet test -c Release
```

O agente deve corrigir problemas introduzidos pelo próprio milestone antes de considerá-lo concluído.

---

# 31. Testes manuais

Funcionalidades dependentes de Windows/WPF devem possuir testes manuais quando testes automatizados não forem suficientes.

Especialmente:

- hotkey;
- tray;
- múltiplos monitores;
- DPI;
- seleção;
- clipboard;
- diálogos;
- UX.

O agente deve informar claramente quando algo exige validação manual.

---

# 32. Git

Git deve ser utilizado como checkpoint permanente.

Cada milestone concluído deve resultar em um commit.

Exemplo:

```text
feat: add WPF application shell
```

```text
feat: add tray integration
```

```text
feat: add global capture hotkey
```

```text
feat: add multi-monitor capture
```

```text
feat: add OCR engine
```

---

# 33. Commits

Commits devem ser:

- pequenos;
- relacionados a uma única mudança;
- descritivos;
- compiláveis sempre que possível.

Evitar:

```text
feat: implement everything
```

Preferir:

```text
feat: add freeze-frame capture overlay
```

ou:

```text
fix: correct DPI coordinate conversion
```

---

# 34. Antes do commit

Antes de criar o commit:

```text
Check scope
      ↓
Build
      ↓
Tests
      ↓
Manual validation
      ↓
Review diff
      ↓
Commit
```

O agente deve verificar o diff antes do commit.

Não incluir:

- arquivos temporários;
- binários desnecessários;
- logs;
- credenciais;
- arquivos locais de configuração;
- artefatos de build.

---

# 35. GitHub

O GitHub representa o checkpoint remoto do projeto.

Após milestones importantes, o estado local deve ser sincronizado com o repositório remoto.

O objetivo é manter uma versão recuperável do projeto.

Releases públicas são marcadas com tags (ex.: `v0.1.0-beta.1`, apontando para `86e3d17`). Commits publicados após a tag (ex.: o M11 em `3bed7be`) fazem parte de `main` mas não daquela release, até uma nova release ser criada.

Não reescrever histórico remoto sem necessidade.

---

# 36. Documentação

Os documentos em `docs/` devem acompanhar decisões estáveis.

Arquivos principais:

```text
docs/
├── product.md
├── ui.md
├── architecture.md
├── development.md
└── ocr-integration.md   (registro histórico da integração do OCR: M6-A/M7-A/M7-B/M7-C)
```

Não atualizar documentos apenas para refletir uma implementação ruim.

Se o código contradiz uma decisão documentada, primeiro determinar se:

1. o código está errado;
2. a documentação está desatualizada;
3. existe uma nova decisão de produto.

---

# 37. Regra de mudança de requisitos

Se durante o desenvolvimento surgir uma nova ideia:

```text
Nova ideia
    │
    ▼
É necessária para o milestone atual?
    │
    ├── Sim → avaliar e implementar
    │
    └── Não → registrar para depois
```

Não transformar cada descoberta em escopo novo.

---

# 38. Backlog futuro

Ideias futuras devem permanecer separadas do código atual.

Exemplos:

- Copy Text;
- JSON;
- CSV;
- Markdown;
- XLSX;
- PDF;
- tradução;
- extração de tabelas;
- código;
- fórmulas;
- AI Vision;
- provedores de IA;
- modelos locais;
- Ollama;
- OpenAI;
- histórico;
- anotações;
- QR/barcode;
- gravação;
- plugins;
- Linux;
- macOS;
- mobile.

A existência dessa lista não significa que esses recursos devem ser implementados agora.

## 38.1 Itens registrados

### Histórico de capturas com recuperação de imagem (registrado na M15)

**Decisão de produto (M15): o histórico da V0.1 permanece somente textual** — ele mantém até 20 resultados OCR em memória, mas não preserva a imagem de cada entrada; copiar ou salvar uma imagem antiga a partir do histórico não é suportado.

Melhoria futura (não implementada):

- Associar cada resultado OCR à imagem da captura correspondente;
- Permitir selecionar uma entrada antiga e copiar ou salvar sua imagem original;
- Manter o limite de 20 entradas;
- Investigar arquivos temporários por sessão como estratégia preferencial, evitando manter 20 bitmaps grandes em RAM;
- Limpar arquivos ao remover entradas do histórico e ao encerrar a aplicação normalmente;
- Considerar encerramentos inesperados, arquivos órfãos, falhas de gravação e ciclo de vida das imagens;
- Não persistir o histórico entre sessões, salvo decisão futura explícita.

---

# 39. Quando parar

O agente deve parar quando:

- os critérios de aceite forem atendidos;
- os testes passarem;
- o build passar;
- não houver problemas conhecidos introduzidos pelo milestone.

Não continuar "melhorando" indefinidamente.

Depois disso:

```text
Implementação
    ↓
Validation
    ↓
Commit
    ↓
Stop
```

---

# 40. Regra contra refactoring prematuro

Não refatorar código que funciona apenas porque uma solução futura poderia ser diferente.

Refatorar quando:

- existe duplicação real;
- existe bug;
- a manutenção está ficando difícil;
- uma nova funcionalidade realmente exige a mudança;
- a estrutura atual impede evolução.

Evitar refatorações especulativas.

---

# 41. Regra contra overengineering

Se uma implementação simples resolve:

```text
usar a implementação simples
```

Não substituir por:

- framework;
- padrão complexo;
- abstração genérica;
- sistema de eventos;
- pipeline;
- mediator;
- container;
- plugin system;

sem necessidade concreta.

---

# 42. Regra de investigação

Quando uma tecnologia apresentar comportamento inesperado, o agente deve investigar antes de criar uma solução alternativa.

Exemplo:

```text
Problema
   ↓
Verificar documentação/API
   ↓
Verificar implementação atual
   ↓
Reproduzir
   ↓
Identificar causa
   ↓
Corrigir
```

Não adicionar workarounds complexos baseados em suposições.

---

# 43. Regra de compatibilidade

A prioridade de compatibilidade do V0.1 é:

1. Windows 11;
2. Windows 10 22H2 ou superior dentro do suporte definido;
3. múltiplos monitores;
4. DPI diferente.

Não sacrificar simplicidade para suportar plataformas que não fazem parte do V0.1.

---

# 44. Regra de UX

Uma implementação tecnicamente correta que produz uma experiência ruim não deve ser considerada concluída.

Verificar sempre:

- resposta rápida;
- feedback durante operações;
- ausência de travamentos;
- mensagens claras;
- comportamento previsível;
- cancelamento;
- ausência de janelas desnecessárias.

---

# 45. Regra de segurança e privacidade

Não introduzir:

- coleta de dados;
- telemetria;
- chamadas externas;
- upload automático;
- API keys;
- credenciais.

Sem decisão explícita de produto.

Screenshots podem conter informações privadas e devem ser tratados como dados locais do usuário.

---

# 46. Regra final para o agente

Antes de implementar qualquer coisa, o agente deve conseguir responder:

```text
O que estou implementando?
Por que isso é necessário agora?
Qual documento define esse comportamento?
Quais arquivos precisam mudar?
Como vou verificar que funciona?
```

Se essas perguntas não tiverem respostas claras, o agente deve parar antes de aumentar o código.

---

# 47. Definition of Done

Um milestone só está concluído quando:

- [ ] escopo foi respeitado;
- [ ] critérios de aceite foram atendidos;
- [ ] código compila;
- [ ] testes passam;
- [ ] validação manual necessária foi realizada;
- [ ] não foram adicionadas funcionalidades fora do escopo;
- [ ] não foram adicionadas dependências desnecessárias;
- [ ] diff foi revisado;
- [ ] documentação continua consistente;
- [ ] commit foi criado;
- [ ] projeto está em um estado recuperável.

**Done significa terminado.**

Não significa "funciona mais ou menos e podemos continuar".

---

# 48. Filosofia

CapParse deve crescer por necessidade.

Não por antecipação.

A prioridade é:

```text
Clareza
   ↓
Correção
   ↓
Simplicidade
   ↓
Experiência do usuário
   ↓
Extensibilidade
```

A extensibilidade é importante, mas não deve dominar o design do V0.1.

O objetivo é construir uma ferramenta pequena que funcione muito bem.

Depois disso, expandir.

---

# 49. Regra absoluta

> Não construir o futuro antes de terminar o presente.

Cada milestone deve deixar o projeto melhor, mais funcional e ainda fácil de entender.

Se uma mudança torna o projeto significativamente mais complexo sem entregar valor imediato ao usuário, ela provavelmente não pertence ao milestone atual.

---

# 50. Estado atual do projeto (continuidade entre sessões)

Esta seção é o ponto de entrada de uma nova sessão. Reescrita na consolidação documental pós-M11 (2026-10), substitui a versão da auditoria de 2026-10-12 (que descrevia o estado de um clone obsoleto); atualizada na sessão M14 (registro do M13 publicado e do trabalho M14 local) e na sessão M15 (preparação da candidata v0.1.0-beta.2: documentação, metadados de versão, procedimento de publicação reproduzível e pacote de validação), na sessão M16 (M16-1 consistência documental pós-publicação da beta.2; M16-2 validação automatizada do OCR em inglês; M16-3 validação manual do erro de OCR pelo usuário; M16-4 registro do erro de captura como risco residual), nas sessões da V0.2 (fase 1: fundação de tema, §51; fase 2: MainWindow, §52; fase 3: SettingsWindow + seletor de tema, §53; fase 4: FirstRunWindow, §55; fase 5: modernização visual do overlay de captura, §56) e na sessão M16-6 (consolidação documental pós-publicação do trabalho M16, das fases 1–5 da V0.2 e do ciclo OCR/memória: publicação em `main`/`origin/main` até `051493d`, working tree limpo), e na sessão de refinamentos da Settings/`MainWindow` (botão de engrenagem na linha de título, altura da `SettingsWindow` por medição, teste de tokens da `MainWindow` — §60; publicado em `9256ec7` após validação manual do usuário) e na sessão de preparação da v0.1.0-beta.3 (bump de versão, pacote de distribuição e tag — §61) e na sessão da Etapa 4 (Settings, persistência e ativação do Modo Direto — §62; trabalho local, sem commit) e na sessão da Etapa 5 (escolha do modo na primeira execução — §63; trabalho local, sem commit), nas sessões dos estágios corretivos e hotfixes (hotkey tradicional no Modo Direto §65, isolamento absoluto entre os modos §66, conflitos de hotkey entre modos mutuamente exclusivos §67, falha residual de registro na transição Direto → Tradicional §68, falha de cópia de texto com clipboard travado §69; todos trabalho local, sem commit) e na sessão do refinamento da bandeja ("Capturar" desabilitado no Modo Direto — §70; trabalho local, sem commit) e na sessão de validação manual da primeira execução (Fases 3A/3B: testes A1–A4.2 no executável Debug — §71; trabalho local, sem commit) e na sessão de diagnóstico da notificação de bandeja (recolha do trace `capparse-trace-a3.log`, exclusões por código/trace e instrumentação adicional opt-in — §71.3; trabalho local, sem commit) e na sessão da confirmação visual própria pós-captura (toast do CapParse: `CaptureConfirmation`/`CaptureToastPresenter`/`CaptureToastWindow` + tooltip da bandeja com o último resultado — §72; trabalho local, sem commit) e na sessão da correção dos canais de confirmação (duplicidade no Modo Direto e "ausência" no Modo Tradicional: o toast próprio é o único canal de confirmação nos dois modos; o balão legado fica apenas no aviso de primeira execução — §73; trabalho local, sem commit) e na sessão da correção da cópia de texto do Modo Direto (falha `CLIPBRD_E_CANT_OPEN` do caminho OLE do clipboard do WPF após a destruição das janelas de overlay; fallback Win32 `CF_UNICODETEXT` em `OcrTextCopier` — §74; trabalho local, sem commit) e nas sessões da tolerância a lock do canal Win32 e do canal único de texto (`OpenClipboard` com janela da thread + instrumentação por estágio — §75; canal único Win32 + fim do stall multi-segundo — §76; todos trabalho local, sem commit à época). Na consolidação das Etapas 1/2, esse trabalho local acumulado foi commitado em `07fa7ea` (fundação do Modo Direto + primeira execução) e `632c671` (toast de confirmação, tooltip da bandeja, canal único Win32 de texto e instrumentação, com testes — §77) e **publicado** em `origin/main` junto com o commit de documentação `df87fdf` (push de 2026-10-28): os marcadores "trabalho local, sem commit" referem-se ao estado de cada sessão na época. Na sessão de preparação da v0.1.0-beta.4 (bump de versão, pacote de distribuição e atualização da documentação — §78), o pacote beta.4 foi gerado e a documentação foi atualizada; o commit de preparação é local (sem push); a tag `v0.1.0-beta.4` e a GitHub Release permanecem pendentes de aprovação/publicação do usuário. O que está marcado como "executado" tem evidência de comando na sessão indicada; o restante vem do histórico Git e da documentação verificada contra o código.

## 50.1 Repositório de referência

- **Repositório principal de trabalho: `C:\Dev\CapParseIntegI`** (branch `main`, remoto `https://github.com/Sweetcheat/CapParse.git`).
- `C:\Dev\CapParse` é um **clone obsoleto** (HEAD `3324900`, 13 commits atrás da linha principal). Ele serviu apenas como fonte de comparação documental na auditoria de 2026-10-12. **Não trabalhar, não commitar e não fazer push a partir dele** (o `origin/main` local dele está desatualizado; um force-push a partir dele apagaria a linha publicada do GitHub).

## 50.2 Estado do repositório (atualizado na preparação da beta.4 — §78)

> **Estado vigente (2026-12-02):** esta subseção é histórica até a beta.4. Desde então, a beta.4 foi publicada (tag `v0.1.0-beta.4` → `9c3ec63`, `a859dee` marca a publicação) e foram publicados em `origin/main`: R2 (`54e49e1`), R3 (`7e456b4`) e as Missões 08 e 09 (código em `cd0831d`, documentação em `7a78b36`). Esse conjunto foi publicado como **`v0.1.0-beta.5`** (pre-release na data deste registro; marcada como estável na conferência de 2026-12-11, ver §82.1; tag `v0.1.0-beta.5` → `ce35241`, 2026-12-02; dados do pacote em §82). Ver §79–§82.

- Branch: `main`; HEAD local = `origin/main` = `df87fdf` (docs: update README and development documentation) — os três commits das Etapas 1/2 (`07fa7ea`, `632c671`, `df87fdf`) foram **publicados** em `origin/main` (push de 2026-10-28).
- Working tree: **limpo ao iniciar a sessão da beta.4**; a sessão atual (preparação da v0.1.0-beta.4, §78) altera apenas `src/CapParse/CapParse.csproj` (bump de versão), `README.md` e `docs/development.md` — commitado no commit de preparação da beta.4 (mensagem `chore: prepare beta.4 release`), sem push.
- O trabalho das Etapas 1/2 (Etapas 1–5, os estágios corretivos/hotfixes §64–§69, o refinamento da bandeja §70, a validação manual da primeira execução §71, a instrumentação de diagnóstico da notificação de bandeja §71.3, a confirmação visual própria §72, a correção dos canais de confirmação §73 e as correções da cópia de texto §74–§76) foi commitado em `07fa7ea` (fundação do Modo Direto + escolha na primeira execução) e `632c671` (toast de confirmação, tooltip da bandeja com o último resultado, canal único Win32 de texto `Win32TextClipboard` e instrumentação `CAPPARSE_TRACE`, com os testes correspondentes — 607/607 aprovados em Debug e Release; validação final do clipboard pelo usuário em §77.1) e publicado em `origin/main`.
- Tag `v0.1.0-beta.1` → `86e3d17`: a release beta publicada **não inclui** o M11, o M12, o M13 nem o M14. A tag não foi movida nem alterada.
- Tag `v0.1.0-beta.2` → `178c940`: release publicada no GitHub em 2026-10-13 ("Latest", 3 assets), com o pacote `build/dist/CapParse-v0.1.0-beta.2-win-x64.zip` (dados em §50.5). `build/dist/CapParse-v0.1.0-beta.1-win-x64.zip` é **desatualizado** (anterior a M11–M14) e não deve ser reutilizado como artefato final.
- Tag `v0.1.0-beta.3` → `8540f8c` (chore: finalize beta.3 release readiness, descendente de `9256ec7`): pacote `build/dist/CapParse-v0.1.0-beta.3-win-x64.zip`; a GitHub Release foi criada pelo usuário em 2026-10-15 (1 asset: o ZIP, SHA-256 `7123857BF0610E1FDADCA8611E0D664D19BAF3A36DD207F06D7582F9C7B083DE`; corpo da release vazio) e o asset foi enviado manualmente.
- **Preparação da v0.1.0-beta.4 (§78, sessão atual)**: pacote `build/dist/CapParse-v0.1.0-beta.4-win-x64.zip` gerado pelo script oficial (dados em §78.3). O commit de preparação é local (sem push); a tag `v0.1.0-beta.4` e a GitHub Release + upload do asset estão **pendentes de aprovação e publicação pelo usuário** — nada foi publicado nesta etapa.
- `.gitignore` ignora `build/dist/` (pacotes de publicação).

## 50.3 Milestones — status

Statuses: **CV** = concluído e verificado (commitado + testes + evidência de validação); **I** = implementado/commitado, validação manual pendente; **P** = planejado; **FI** = investigação futura.

| Milestone | Status | Commit(s) | Observação |
| --- | --- | --- | --- |
| M0 — Repository Foundation | CV | `ab09abf` | — |
| M1 — WPF Application Shell | CV | `c142ecb` | — |
| M2 — Tray Integration | CV | `47a403d` | — |
| M3 — Global Hotkey | CV | `a1306d5` | `Ctrl + Shift + X` |
| M4 — Monitor Discovery and Capture | I (código + testes; validação manual multi-monitor/DPI sem evidência no repositório) | `7325645`, `3657169`, `69653dd`, `8596164` | — |
| M5 — Freeze-Frame Selection Overlay | I (código + testes; validação manual de overlay/DPI sem evidência no repositório) | `7fc544a`, `ea059bf` | fixes posteriores: `2de9f78`, `d13e5a4`, `3fc8ee7`, `a32b480`, `a79724d` |
| M6 — Image Crop Pipeline | CV (código + testes) | `3324900` | — |
| M7 — OCR Engine | CV (commitado; 146/146 testes na época; avaliação M7-C registrada) | `3c0da24` | engine + modelos + coleção de qualidade; registro em `docs/ocr-integration.md` |
| M8 — Processing/Loading UX | CV (commitado) | `e383d90` | `OcrCoordinator` (engine lazy em thread pool), `OcrRunState`, cancelamento de execução obsoleta, estado de processamento na janela |
| M9/M10 — Resultado + Generate Text | CV (commitado; o commit agrupa apresentação e cópia de texto) | `61379b7` | resultado na janela principal + `OcrTextCopier` + `WpfTextClipboard` |
| — Trabalhos adicionais publicados no beta | CV (commitados) | `f2c1036` (pt-BR), `a097cfa` (histórico de sessão), `f67b3a3` (instância única), `d9bdef1` (double-click do tray restaura a janela), `86e3d17` (README bilíngue, tag da beta) | — |
| M11 — Copy Image | CV (commitado e **publicado**; 209/209 testes em Debug e Release) | `3bed7be` | `CropImageCopier` + `WpfImageClipboard` (DIB em memória, DPI efetivo), botão "Copiar imagem", 8 testes com fake; **fora da release `v0.1.0-beta.1`** |
| M12 — Save Image | CV (commitado e **publicado** em `1edd9f1`; validação manual do diálogo registrada em `6401b4b`) | `1edd9f1` | `CropImageSaver` + `WpfCropImageSaveDialog` (diálogo padrão, PNG c/ tag de DPI, nome sugerido único), botão "Salvar imagem", 19 testes com fake do diálogo; **fora da release `v0.1.0-beta.1`** |
| M13 — Settings | CV (commitado e **publicado** em `main` no GitHub: `5180b52` + `e3560cc`; correção da captura de teclas da SettingsWindow — handler `PreviewKeyDown` nunca foi ligado no XAML, e a validação de F-keys foi corrigida para os códigos VK reais 0x70–0x87; 326/326 testes em Debug e Release; fluxo completo validado em runtime no Windows via harness; restam ao usuário o clique físico no menu do tray e teclas físicas com modificadores) | `5180b52`, `e3560cc` | `SettingsWindow` (tray → Configurações), `Configuration/` (`HotkeySetting`, `HotkeyInput`, `HotkeyRecovery`, `AppSettings`), persistência em `%LOCALAPPDATA%\CapParse\settings.json`, 98 testes novos no total; **fora da release `v0.1.0-beta.1`** |
| M14 — UX Polish | CV (commitado e **publicado** em `main`: `a7d2c22` + `c4e76fd`; 331/331 testes em Debug e Release; validação manual concluída pelo usuário — interface, apresentação de primeira execução, feedbacks de cópia e fluxos funcionais) | `a7d2c22`, `c4e76fd` | construção assíncrona do overlay (`CreateAsync`, sem `Dispatcher.PushFrame`), `FirstRunWindow` (flag `FirstRunPresented` em `settings.json`), `ProgressBar` de processamento, diálogo de erro de captura `OKCancel` com retry, guards de shutdown em `RecognizeCropAsync`, ajustes de layout (feedbacks em slots fixos sob os botões; `FirstRunWindow` 520×300); atalhos pós-seleção (`ui.md` §22) fora do escopo (combinações não definitivas); **fora da release `v0.1.0-beta.1`** |
| M15 — V0.1 Validation | CV (commitado em `178c940`, push para `origin/main`, tag `v0.1.0-beta.2` e release GitHub publicadas em 2026-10-13): documentação consistente, backlog (histórico com imagem), procedimento de publicação reproduzível (`build/publish-win-x64.ps1`), metadados de versão `0.1.0-beta.2`, pacote `CapParse-v0.1.0-beta.2-win-x64.zip` publicado na release; validação manual do produto informada pelo usuário (§28) | `178c940` | o OCR em inglês foi validado na M16-2 (testes automatizados com o modelo real) e o caminho de erro de OCR foi validado pelo usuário na M16-3; resta (M16): o caminho de erro de captura (§28, item `[ ]` — risco residual, M16-4) |
| M16 — Beta Feedback & Stabilization | Concluída nos itens M16-1 a M16-4 e M16-6: M16-1 (consistência documental pós-beta.2) e M16-2 (validação automatizada do OCR em inglês — 2 smoke tests com o modelo real) publicadas em `04c293f`; M16-3 (validação manual do erro de OCR) concluída pelo usuário — ressalva mantida: o retry de inicialização do OCR na mesma sessão continua coberto apenas pelo teste automatizado `OcrCoordinatorTests.InitializationFailure_LeavesTheCoordinatorUsable`; M16-4 (registro do erro de captura como risco residual) encerrada como registro documental, sem gatilho reproduzível confirmado; M16-6 (consolidação desta seção) concluída neste commit; **pendente**: M16-5 (remoção dos diagnósticos `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` — preservados no código) aguarda decisão explícita do usuário | `04c293f` + commit M16-6 | feedback cotidiano do usuário como fonte principal; bugs triados por impacto × reproduzibilidade |
| V0.2 — Modernização visual (temas + janelas) | Fases 1–5 implementadas e **publicadas** (fases 1–4: `5a8446e`, §51–§53/§55; fase 5: `bdfde50`, §56; ícone mascote: `1df2a45`); 363/363 testes em Debug e Release na época; refinamentos de Settings/`MainWindow` da sessão §60 **publicados** em `9256ec7` (botão de engrenagem na linha de título da `MainWindow`, altura da `SettingsWindow` 620→612 por medição, teste de tokens da `MainWindow` — suíte agora 412) após validação manual completa do usuário no executável (duas rotas de Settings, instância única, temas, teclado, estados, DPI 100/125/150) | `1df2a45`, `5a8446e`, `bdfde50`, `9256ec7` | fase 1: fundação de tema (tokens, `ThemeService`, persistência); fase 2: `MainWindow`; fase 3: `SettingsWindow` + seletor de tema; fase 4: `FirstRunWindow`; fase 5: overlay de captura (destaque por corte do escurecimento + borda de acento + escurecimento por tema); asset `.ico` da mascote integrado (`src/CapParse/Assets/capparse.ico` como ícone do executável, da janela principal e da bandeja); §60: botão de Configurações na linha de título da `MainWindow` (mesma entrada do tray) |
| Futuro — HDR Capture & Tone Mapping | FI | — | `product.md` §9; `architecture.md` §45.1 |
| Futuro — Spreadsheet Conversion | FI | — | `product.md` §9; `architecture.md` §45.2 |

Notas sobre o M11:

- validação automatizada: build Debug/Release com 0 erros e **209/209 testes aprovados em ambas as configurações** (sessão de commit, 2026-10);
- um rebuild completo (`--no-incremental`) identificou **3 avisos preexistentes** em arquivos fora do escopo do M11 (`FrozenOverlaySession.cs` CS8625 e `OcrCollectionGeneratorTests.cs` xUnit2020) — não atribuir esses avisos ao novo recurso;
- validação manual do paste em aplicações de destino (Discord, Paint etc.) ainda pendente.

Notas sobre o M12:

- validação automatizada: build Debug/Release com 0 erros e **228/228 testes aprovados em ambas as configurações** (sessão do M12); os testes gravam PNGs reais em disco (diretório temporário) e os decodificam de volta para verificar pixels e DPI;
- um rebuild completo (`--no-incremental`) em ambas as configurações confirma apenas os 3 avisos preexistentes do M11 (o CS8625 de `FrozenOverlaySession.cs` é contado duas vezes — projeto principal e projeto temporário do WPF) — nenhum aviso novo foi introduzido;
- validação manual concluída pelo usuário no Windows: o fluxo completo funcionou corretamente — `Ctrl+Shift+X` congela a tela e inicia a seleção; após a seleção da região, o botão "Salvar imagem" abre o diálogo padrão do Windows; o diálogo sugere um nome `CapParse` com data/hora; o usuário escolhe o destino e salva; a imagem é gravada no arquivo escolhido. (O agente também registrou, na sessão do M12, evidência de startup da aplicação em sessão interativa.)

## 50.4 Comportamentos publicados que difere dos documentos originais

Decisões de produto tomadas na linha principal (registradas aqui para evitar "corretivas" involuntárias em sessões futuras):

1. **Double-click do tray restaura a janela principal** — não inicia captura (a captura é por hotkey ou menu "Capturar"). Diferente do `product.md`/`ui.md` originais.
2. **A janela principal é a view do resultado** — não há um "action selector" separado nem uma janela de resultado dedicada; as ações são explícitas na própria janela (Copiar texto / Copiar imagem / Salvar imagem) + histórico da sessão.
3. **Inicialização do OCR é lazy** via `OcrCoordinator` (thread pool, primeira execução), não antecipada na startup.
4. **Interface em pt-BR** (janela, tray, mensagens de erro).
5. **Instância única** por mutex (`CapParse.SingleInstance.v1`); segunda instância exibe mensagem e encerra.
6. **Histórico de OCR em memória**, por sessão (máximo de entradas, imutável, mais recente primeiro).
7. **Settings (M13)**: o atalho de captura é configurável na janela `SettingsWindow` (menu do tray "Configurações") e persistido em `%LOCALAPPDATA%\CapParse\settings.json`. O arquivo guarda somente a combinação (modificadores + tecla virtual) — nenhum dado pessoal. Quando o atalho salvo não pode ser registrado (outro aplicativo o está usando), o app ativa o padrão `Ctrl + Shift + X` e informa o usuário; o arquivo passa a ser gravado apenas com o atalho efetivamente ativo. Teclas aceitas: letras, números e F1–F24.

## 50.5 Evidências de build e testes

- Preparação da v0.1.0-beta.4 (sessão atual, §78): `build/publish-win-x64.ps1` (Release) — 0 erros, **607/607 aprovados** (incluindo os smoke tests de OCR com o modelo real); 1 aviso — o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`; nenhum aviso novo. Build + testes complementares em **Debug** — 0 erros, **607/607 aprovados**; mesmo aviso preexistente. Pacote: `build/dist/CapParse-v0.1.0-beta.4-win-x64.zip` — **104.755.029 bytes (99,9 MB)**, SHA-256 `727028263DF57648C246362D7A55ECDB9426843E2640CB99C18A1DB7F2D771D1` (recalculado independentemente com `certutil`, idêntico ao do script); 5 entradas (`CapParse.exe` 191.845.526 bytes, `ProductVersion` embutida `0.1.0-beta.4+df87fdf8430d29b32cf90783f52ae5054f4420e5`, `FileVersion` `0.1.0.0` + 4 modelos), sem PDB, `.lib` ou artefatos de desenvolvimento. Teste em diretório limpo (agente): extração para `C:\tmp\capparse-beta4-xw17`, inicialização estável por ~15 s (WorkingSet ~138,9 MB) sem depender do ambiente de desenvolvimento e encerramento limpo — cobre inicialização, não OCR (mesma limitação da M15: o OCR a partir do pacote embalado só pode ser validado interativamente).
- Refinamento da bandeja — "Capturar" desabilitado no Modo Direto (sessão atual, §70): baseline pré-mudança **554/554** aprovados em Debug (suíte das Etapas 1–5 + hotfixes §64–§69, verificada por timestamps: build e testes concluíram antes da criação de qualquer arquivo novo desta sessão). `dotnet build` + `dotnet test` em **Debug** — 0 erros, **559/559 aprovados** (554 anteriores + 5 novos em `TrayMenuTests`); em **Release** — 0 erros, **559/559 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. Validação automática cobre: o item "Capturar" habilitado por padrão, `SetCaptureEnabled(false)` desabilitando-o (e `true` reabilitando), o clique disparando o callback de captura, os itens Configurações/Sair funcionando com o "Capturar" desabilitado e a ordem/descrição dos três itens. A decisão de modo (quais estados commitado/pendente desabilitam o item) é o guard puro já coberto por `HotkeyTransactionTests` (`TraditionalCaptureAllowed`); a inspeção visual do item acinzentado foi observada pelo usuário nas Fases 3A/3B (§71: desabilitado no A3 — Modo Direto; habilitado no A2/A4.2 — Modo Tradicional) e o fluxo completo com as configurações em execução foi exercitado nesses mesmos cenários (hotkey, captura, bandeja); os demais itens de §70.4 permanecem como registrados.
- Etapa 5 — escolha do modo na primeira execução (sessão atual, §63): baseline pré-mudança com 476/476 aprovados em Debug e Release (consolidação da auditoria das Etapas 1–4). `dotnet build` + `dotnet test` em **Debug** — 0 erros, **483/483 aprovados** (476 anteriores + 7 novos: `FirstRunWindow` — choice padrão `Deferred`, três botões de escolha (setam a choice e fecham a janela), apresentação explica os dois modos + nota dos atalhos (5); `AppSettings` — a escolha do Modo Direto persiste o flag sem criar nenhuma hotkey, e a escolha/adiamento do Modo Tradicional mantém o modo desativado entre inicializações (2)); em **Release** — 0 erros, **483/483 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. Validação automática cobre: a janela nunca cria hotkey por si (a choice é apenas um dado), `Close()` sem escolha mantém `Deferred`, o layout da Etapa 1 (`SizeToContent=Height` + teto do `ScrollViewer`) continua íntegro, e a persistência reusa o `settings.json` existente (`DirectModeEnabled` + `FirstRunPresented`) sem novo mecanismo. A apresentação de primeira execução em execução foi **validada pelo usuário** nas Fases 3A/3B (§71: A1 tela sem cortes, A2 "Agora não", A3 "Modo Direto" — persistência e nenhum atalho criado automaticamente, A4.1 Enter/Tradicional, A4.2 X/Esc), com a ressalva da notificação de bandeja em §71.3 (investigação em aberto). Permanece pendente no desktop real: a configuração subsequente dos atalhos diretos nas Settings e o comportamento em DPI/monitores reais (incluindo a validação visual da Etapa 1).
- Etapa 4 — Settings, persistência e ativação do Modo Direto (sessão atual, §62): baseline pré-mudança com 447/447 aprovados em Debug. `dotnet build` + `dotnet test` em **Debug** — 0 erros, **476/476 aprovados** (447 anteriores + 29 novos: `DirectHotkeyApplierTests` (9), migração/defaults/fallback por campo/clone/slots do `AppSettings` (10), `TrySaveToFolder`/`UniqueFileName` no `CropImageSaver` (10)); em **Release** — 0 erros, **476/476 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. Validação automática cobre: defaults e migração de configurações antigas (modo direto nunca se ativa sozinho), conflitos entre os quatro slots, transação de registro (desativar não registra; ativar registra só o configurado; falha restaura o estado anterior), nomes únicos sem sobrescrita e cancelamento silencioso do diálogo na política manual. **Pendente no desktop real** (usuário): a UI da `SettingsWindow` completa (gravação das 4 hotkeys, toggle, pasta, temas), o registro global real das hotkeys diretas e a execução das ações diretas (copiar/OCR/salvar) com feedback de bandeja, em DPI/monitores reais.
- Refinamentos de Settings/`MainWindow` (sessão atual, §60): `dotnet build` + `dotnet test` em **Debug** — 0 erros, **412/412 aprovados** (411 anteriores + 1 novo: `MainWindow_OnlyUsesTokensThatExistInBothThemes`); em **Release** — 0 erros, **412/412 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. `git diff --check` limpo; diff limitado a `src/CapParse/MainWindow.xaml`, `src/CapParse/MainWindow.xaml.cs`, `src/CapParse/App.xaml.cs`, `src/CapParse/SettingsWindow.xaml`, `tests/CapParse.Tests/ThemeServiceTests.cs` e a documentação (`ui.md`, `architecture.md`, `development.md`) — OCR, captura, overlay, tray e hotkeys inalterados. Altura da `SettingsWindow` definida por **medição** com o harness offscreen (`%TEMP%\CapParseThemeHarness`, modo `measure`, estendido nesta sessão): chrome da janela 39 dip, largura do cliente 444 dip e alturas de conteúdo **568.67** (Current com nota de 2 linhas — o estado mais alto) / **550.68** (Recording com erro de 2 linhas) / **552.71** (Confirm) dip, idênticas nos dois temas → `Height` 620→**612** (chrome 39 + teto 569 + 4 dip de folga para variação de métricas de fonte entre máquinas). Renders offscreen dos 6 combinações estado×tema em 612 (sem corte de conteúdo; rodapé a ~24 dip do painel Tema) e da `MainWindow` nos dois temas (glifo da engrenagem U+E713 presente, via `Segoe Fluent Icons` com fallback `Segoe MDL2 Assets`) inspecionados com Vision (10/12 imagens da sessão). `settings.json` do usuário intocado (SHA-256 idêntico antes/depois: `557D8EB7…8BAE31DC`). **Validação manual concluída pelo usuário** no executável (duas rotas de Settings, mesma instância ativada, temas claro/escuro, tooltip/hover/foco com Tab/Enter/Espaço, estados Current/Recording/Confirm com erro, rodapé sem corte, DPI 100/125/150). Publicado em `9256ec7` (push para `origin/main`).
- V0.2 fase 5 (sessão atual, modernização visual do overlay de captura): `dotnet build` + `dotnet test` em **Debug** — 0 erros, **363/363 aprovados** (359 anteriores + 4 novos: `MonitorOverlayWindowTests` — geometria do escurecimento: superfície integral, furo sobre a seleção, seleção de área zero ignorada, furo registrado como dado); em **Release** — 0 erros, **363/363 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. `git diff --check` limpo; diff revisado: apenas `UI/MonitorOverlayWindow.cs`, `UI/FrozenOverlaySession.cs` (constante `DimOpacity` + construtor), `Themes/Theme.{Light,Dark}.xaml` (token `OverlayDimBrush`) e `tests/CapParse.Tests/MonitorOverlayWindowTests.cs` (novo) — a lógica de revelação em dois frames, congelamento, coordenadas, seleção, DPI e multi-monitor é **inalterada** (verificado no diff). **Vision validado na sessão** (imagem de teste inspecionada com sucesso; 11/12 imagens usadas). Validação visual do overlay real (executável, tema dark via `System`/`AppsUseLightTheme=0`): o overlay em repouso mostra o desktop congelado com o novo escurecimento dark (40%) — conteúdo mais reconhecível que o anterior (50%); durante a seleção, a área é destacada a brilho pleno (corte no escurecimento) com borda de acento de 2px — em ambos os estados, sem flash preto, sem janelas residuais, app vivo em todos os checkpoints e encerrado limpo. O tema light foi validado por render offscreen (harness) nos dois estados (repouso/seleção), pois a preferência do usuário é `System`→dark e o `settings.json` não pode ser alterado. **Limitações:** o driver sintético de mouse (`SendInput`) não produziu a seleção exata coordenada que foi enviada (o retângulo visível aparece deslocado/estreito; a seleção final do run resultou em cancelamento — janela principal em estado ocioso) — artefato do driver em monitor 133%, não do aplicativo (a seleção real foi validada pelo usuário na M15); a inspeção do flash preto em tempo de execução continua coberta pela lógica de revelação em dois frames inalterada + a ausência de flash nos frames capturados, não por gravação de vídeo; a validação humana (incluindo a preferência light no executável) permanece pendente com o usuário. `settings.json` do usuário intocado (SHA-256 idêntico antes/depois). PNGs de referência: `%TEMP%\overlay-{before,after}-{rest,drag,result}.png` (executável) e `%TEMP%\overlay-{before,after}-{light,dark}-{idle,select}.png` (harness offscreen).
- V0.2 fase 4 (sessão atual, modernização visual da `FirstRunWindow`): `dotnet build` + `dotnet test` em **Debug** — 0 erros, **359/359 aprovados** (358 anteriores + 1 novo: `FirstRunWindow_OnlyUsesTokensThatExistInBothThemes`); em **Release** — 0 erros, **359/359 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. Validação visual offscreen (harness descartável em `%TEMP%\CapParseThemeHarness`, estendido nesta fase com o modo `firstrun`/`firstrun-swap`): renders 520×300 da `FirstRunWindow` nos dois temas com a paleta exata dos tokens (light: `FFFFFF`/`F3F4F6`/`2E6BE6`/`464E58`/`1A1E24`/`D6DAE0`; dark: `22262E`/`1A1D23`/`5B93FF`/`B9C0CA`/`F1F3F6`/`39404C`) e sem nenhum controle sem tema; troca ao vivo (uma instância: render light → dicionário trocado para dark → render) produz contagens de pixels idênticas entre os dois temas (mesmo layout, paleta trocada) — re-tematização sem reinício; geometria do botão "Começar" medida no accent: `x=37, y=232, 130×31` nos dois temas (invariante); `settings.json` do usuário não tocado (SHA-256 idêntico antes/depois dos runs do harness). **Limitação:** a inspeção visual humana/modelada **não pôde ser realizada nesta sessão** — o modelo da sessão não aceita imagens (a política de Vision, `AGENTS.md` §39/§54, exige declarar isso explicitamente); os histogramas/medições de pixels acima são evidência objetiva complementar, não substituto da avaliação visual; estados interativos (hover, pressed, anel de foco) existem nos templates, mas não foram exercitados por interação real; o fluxo real de primeira execução no executável (com a flag re-armada) não foi exercitado nesta sessão — permanece a validação manual do usuário.
- M16-3 (validação manual informada pelo usuário, pacote beta.2 extraído): o usuário renomeou a pasta `models/`, abriu o aplicativo e iniciou uma captura — o aplicativo exibiu uma mensagem informando que não era possível capturar, sem travar nem encerrar; depois de fechar o aplicativo, restaurar o nome da pasta e reabri-lo, a captura voltou a funcionar normalmente. O texto exato da mensagem **não foi registrado** e o agente **não executou** esta validação. Observação: a recuperação ocorreu com reinício do aplicativo — o retry dentro da mesma sessão (próxima captura após a falha de inicialização do engine, sem reiniciar) não foi exercitado manualmente e permanece coberto apenas pelo teste automatizado `OcrCoordinatorTests.InitializationFailure_LeavesTheCoordinatorUsable`.
- M16-4 (sessão atual, registro documental — sem mudança de código): o caminho de erro de captura (`App.xaml.cs`: o `catch` da construção da sessão reseta a guarda `_captureInFlight` e exibe o diálogo amigável com retry quando o app não está em encerramento) foi inspecionado por código; **não há gatilho reproduzível confirmado** para exercitá-lo diretamente em desktop real (uma falha de enumeração de monitores/`BitBlt` não pode ser induzida de forma controlada). Risco residual da V0.1: o comportamento do diálogo de erro de captura (mensagem amigável, app não fica bloqueado) depende da guarda inspecionada, sem evidência de teste automatizado nem de validação manual.
- M16-2 (sessão atual, validação automatizada do OCR em inglês): 2 novos smoke tests em `OcrSmokeTests` (modelo real PP-OCRv6 Small, imagens sintéticas Segoe UI 32 pt, preto sobre branco, 1200×220 — mesmo padrão do caso PT): entrada `Settings` → reconhecido `Settings` (773,7 ms); entrada `Capture image` → reconhecido `Capture image` (976,8 ms, espaço preservado); o caso PT continua exato (`Olá, ação, coração, informação e português.`, confidence 0,98). `dotnet build` + `dotnet test` em **Debug** e **Release** — 0 erros, **333/333 aprovados** em ambas (331 anteriores + 2 novos); apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`. **Isenção:** esta é validação automatizada com imagens sintéticas — não substitui a validação manual do aplicativo pelo usuário (opcional para o inglês) e não exercita os diálogos de erro (M16-3/M16-4).

- M15 (sessão atual, preparação da beta.2): `dotnet restore` + `dotnet build` + `dotnet test` em **Debug** — 0 erros, **331/331 aprovados**; em **Release** (via `build/publish-win-x64.ps1`) — 0 erros, **331/331 aprovados** (incluindo os 4 smoke tests com o modelo real PP-OCRv6); apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo. Publish `win-x64` self-contained single-file (`PublishSingleFile=true` + `IncludeNativeLibrariesForSelfExtract=true` — o mesmo layout do beta.1, cujo comportamento em campo o usuário validou): o executável embute o runtime .NET e as nativas (onnxruntime, SkiaSharp); FileVersion `0.1.0.0`, ProductVersion `0.1.0-beta.2`. Pacote: `build/dist/CapParse-v0.1.0-beta.2-win-x64.zip` — **104.227.368 bytes (99,4 MB)**, SHA-256 `DB6D4606A6A1CE58071B3E06A1317A0212325D5934AF5D1C0A955EC19128A6EC`; 5 entradas (`CapParse.exe` 181,8 MB + `models/v6/*` + classificador v5), sem PDB, `.lib` ou artefatos de desenvolvimento. **Teste em diretório limpo (agente)**: o ZIP foi extraído para uma pasta temporária nova e o `CapParse.exe` inicializou e permaneceu estável (~15 s) sem depender do ambiente de desenvolvimento, encerrando-se limpo. **Restante ao usuário:** executar o pacote beta.2 em computador externo — a captura completa + OCR a partir do pacote embalado exige seleção interativa (o OCR é lazy e não pode ser gatilho headless); o teste limpo cobriu inicialização, não OCR.
- M15 (validação manual informada pelo usuário): o usuário reportou todos os itens da validação do produto como OK — interface e captura (hotkey + captura completa, ausência de flash preto e janelas residuais, `Esc`, tray Capturar/Configurações/Sair, duplo clique no tray), funcionalidades (copiar a imagem e colá-la no Paint; alterar a hotkey, reiniciar e confirmar a persistência; sair durante OCR em andamento) e confiabilidade (captura, OCR, cópia e salvamento em modo avião; múltiplos monitores com escalas diferentes, se disponíveis; fallback quando a hotkey já está ocupada). O agente **não** executou essas validações; o mapeamento item a item com o checklist do §28 está registrado ali.
- Decisão sobre os modelos v5 (M15): o preset `PPOCRv6Small` do RapidOcrNet 4.2.0 (verificado por reflexão contra o pacote) referencia `models/v6/PP-OCRv6_det_small.onnx`, `models/v6/PP-OCRv6_rec_small.onnx`, `models/v6/ppocrv6_dict.txt` e `models/v5/ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx` (classificador de orientação). Os demais três arquivos v5 (`ch_PP-OCRv5_mobile_det.onnx`, `latin_PP-OCRv5_rec_mobile_infer.onnx`, `ppocrv5_latin_dict.txt`) pertencem ao preset PP-OCRv5 mobile, que o aplicativo nunca carrega — eles chegam à saída de publish apenas pelo target do próprio pacote. Decisão: **manter o classificador v5** (obrigatório em runtime) e **remover os três arquivos v5 não utilizados do pacote distribuído** (passo explícito do `build/publish-win-x64.ps1`), validado pelos 331 testes (incluindo os smoke tests com o modelo real) e pelo teste em diretório limpo. Nenhum arquivo foi removido do repositório.
- M14-ajustes de layout (sessão atual): `dotnet build` e `dotnet test` em Debug e Release — 0 erros, **331/331 aprovados** em ambas as configurações; apenas o aviso preexistente xUnit2020. Validação visual (agente, Windows): app lançado em Release com a primeira execução re-armada — `Bem-vindo ao CapParse` (520×300) e `CapParse` (960×560) inspecionados via UIAutomation (bounding boxes exatos: margens de 36px simétricas e botão "Começar" 130×32 na primeira execução; na janela principal, botões 120×30 com colunas de 16px e slots de feedback de 110×16 permanentes sob cada botão — geometria invariante à exibição das mensagens) e screenshots; processo encerrado e `settings.json` restaurado a `FirstRunPresented: true`.
- M14 (validação manual do usuário, sessão atual): o usuário concluiu a validação manual do M14 — interface (janela principal, feedbacks de cópia/salvamento exibidos), apresentação de primeira execução e os fluxos funcionais da aplicação (captura/OCR/copiar/salvar).
- M14 (sessão atual): `dotnet build` e `dotnet test` em Debug e Release — 0 erros, **331/331 aprovados** em ambas as configurações; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` (o CS8625 preexistente de `FrozenOverlaySession.cs` foi **resolvido** com o parâmetro `failureHook` agora declarável como anulável — nenhum aviso novo). Validação manual parcial (agente, Windows): app lançado em Release — janela principal + apresentação de primeira execução ("Bem-vindo ao CapParse") exibidas, flag `FirstRunPresented` gravada em `settings.json`, processo encerrado. O restante da validação manual foi concluído pelo usuário (linha anterior).
- M13-corr (sessão da correção): `dotnet build` e `dotnet test` em Debug e Release — 0 erros, **326/326 aprovados** em ambas as configurações; apenas os 3 avisos preexistentes do M11 (CS8625 em `FrozenOverlaySession.cs` contado duas vezes + xUnit2020 em `OcrCollectionGeneratorTests.cs`) — nenhum aviso novo. Validação em runtime no Windows: harness temporário (fora do repositório) executou o app em ambiente completo (tray + hotkey global + janela principal), abriu a `SettingsWindow` real via `ShowSettings()` e dirigiu o fluxo por eventos WPF — clique em "Alterar atalho" (foco confirmado no alvo de captura), tecla pressionada → feedback de combinação inválida (prova de que a tecla foi capturada), `Esc` → cancela sem alterar o atalho, segunda entrada em modo gravação, modificador sozinho ignorado. **PASS completo.** O que o harness não cobre: cliques físicos no menu do tray e teclas físicas com modificadores (estado `Keyboard.Modifiers` é de dispositivo); essas duas pontas permanecem como validação manual do usuário.
- M13 (sessão do commit): `dotnet build` e `dotnet test` em Debug e Release — 0 erros, **296/296 aprovados** em ambas as configurações; apenas os 3 avisos preexistentes do M11 — nenhum aviso novo; startup da aplicação validado no Windows (processo estável por ~12 s, encerramento limpo).
- M12 (sessão do commit, 2026-10): `dotnet build` e `dotnet test` em Debug e Release — 0 erros, **228/228 aprovados** em ambas as configurações; rebuild completo (`--no-incremental`) confirma apenas os 3 avisos preexistentes.
- M11 (sessão de commit, 2026-10): `dotnet build` e `dotnet test` em Debug e Release — 0 erros, **209/209 aprovados** em ambas as configurações.
- M7 (registro histórico): 146/146 em Debug e Release na época do commit `3c0da24`; avaliação de qualidade do modelo em `docs/ocr-integration.md` §10 e `tests/CapParse.Tests/TestData/Ocr/reports/`.
- A suíte cresce com os milestones (146 → 209 → 228 → 296 entre M7, M11, M12 e M13): comparar sempre com o total da suíte atual, não com números históricos.

## 50.6 Próximos passos

A M15 está concluída: as alterações foram commitadas em `178c940`, o push para `origin/main` foi concluído, a tag `v0.1.0-beta.2` foi criada e a release foi publicada no GitHub em 2026-10-13 com o ZIP de `build/dist/` (a tag e o pacote da beta.1 permanecem intactos).

M16 (Beta Feedback & Stabilização) — itens M16-1 a M16-4 concluídos e M16-6 concluída nesta sessão:
1. M16-1 consistência documental pós-beta.2 — **publicada** em `04c293f`;
2. M16-2 validação automatizada do OCR em inglês — **publicada** em `04c293f` (2 smoke tests com o modelo real; 333/333 em Debug e Release na época; evidência em §50.5);
3. M16-3 validação manual do caminho de erro de OCR — **concluída pelo usuário** (pasta `models/` renomeada no pacote beta.2 extraído: mensagem amigável, app estável, recuperação após restaurar a pasta e reiniciar; evidência em §50.5). Ressalva mantida: o retry de inicialização do OCR na mesma sessão (próxima captura após a falha, sem reiniciar) continua coberto apenas pelo teste automatizado `OcrCoordinatorTests.InitializationFailure_LeavesTheCoordinatorUsable`;
4. M16-4 registro do caminho de erro de captura como risco residual — **encerrada** como registro documental (§28, §50.7; sem gatilho reproduzível confirmado);
5. M16-5 remoção dos diagnósticos `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` — **pendente de decisão explícita do usuário** (candidata; os diagnósticos permanecem preservados no código até a decisão);
6. M16-6 consolidação da documentação de continuidade (esta seção) — **concluída** neste commit.

V0.2 (Modernização visual) — fases 1–5 **publicadas** (`5a8446e` fases 1–4, `bdfde50` fase 5; ícone mascote em `1df2a45`): fundação de tema §51, `MainWindow` §52, `SettingsWindow` + seletor §53, `FirstRunWindow` §55, overlay de captura §56. O asset `.ico` da mascote foi integrado em `src/CapParse/Assets/capparse.ico` (ícone do executável via `ApplicationIcon`, janela principal via recurso WPF e bandeja via `NotifyIcon`, com descarte do `Icon` no `ExitApplication`). Pendência:
1. Validação humana completa no executável (dois temas, estados interativos (hover/foco), seletor, overlay em repouso/seleção, multi-monitor/DPI) — pendente de confirmação do usuário, exceto a apresentação de primeira execução, validada nas Fases 3A/3B (§71); não presumir que os demais itens já foram realizados.

Ciclo de OCR/memória (P1 + experimento A/B + promoção `noarena`) — **publicado** (`9faccef`, `e307ac8`, `051493d`) e encerrado; a validação manual da aplicação (inicialização, captura, OCR, cópia de texto e imagem, salvamento e encerramento) foi realizada pelo usuário.

Próximos passos — dependem de decisões e validações do usuário (nenhum deles deve ser presumido como já realizado):

0. Revisão e commit do trabalho local acumulado (Etapas 1–5, estágios corretivos/hotfixes §64–§69, refinamento da bandeja §70 e registro de validação §71) — **concluído e publicado**: commitado em `07fa7ea`, `632c671` e `df87fdf` e publicado em `origin/main` (push de 2026-10-28).
1. Validar manualmente a V0.2 no executável, caso ainda não tenha sido feito (o refinamento §60 — temas, botão de Settings, `SettingsWindow`, teclado e DPI — já foi validado pelo usuário antes de `9256ec7`; a apresentação de primeira execução foi validada nas Fases 3A/3B — §71; resta, se não exercitado, o overlay em uso real).
2. Decidir se os diagnósticos `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` devem ser removidos (M16-5) ou mantidos.
3. Publicação da GitHub Release da `v0.1.0-beta.3` — **concluída pelo usuário** (2026-10-15, upload de `build/dist/CapParse-v0.1.0-beta.3-win-x64.zip`).
4. **Publicar a v0.1.0-beta.4** (preparada em §78; commit de preparação local feito; pendente de aprovação do usuário): tag anotada `v0.1.0-beta.4` + push e GitHub Release + upload manual de `build/dist/CapParse-v0.1.0-beta.4-win-x64.zip`.

O feedback cotidiano do usuário é a fonte principal da M16; bugs encontrados são triados por impacto × reproduzibilidade, com correção mínima + teste de regressão quando reproduzível.

Restrição operacional: o OCR a partir do pacote beta.2 embalado só pode ser validado interativamente (usuário, em computador externo) — não há gatilho headless para a captura.

## 50.7 Problemas conhecidos, riscos e limitações

- OCR (PP-OCRv6 Small, medido no M7-C): fonte pequena em fundo escuro degrada severamente; espaços entre palavras/tokens são frequentemente perdidos no texto reconstruído.
- A arena de memória da CPU do ONNX Runtime (`EnableCpuMemArena=true`, o
  antigo padrão) retinha o alocamento de pico pelo lifetime da sessão
  (WorkingSet do processo ~2 GB na avaliação M7-C; não é memória exclusiva do
  OCR). **Causa confirmada pelo experimento A/B (§58 / `ocr-integration.md`
  §11.4.1)** e **corrigida pela promoção da variante `noarena` para padrão de
  produção (§59 / `ocr-integration.md` §11.6, decisão do usuário):** o engine
  agora inicia as sessões com `EnableCpuMemArena=false` e
  `EnableMemoryPattern=true` — pico ~0,47 GB e platô ~0,40 GB (Working Set),
  custo de latência ~+2,5% e qualidade inalterada (texto byte-idêntico no
  M7-C). As variantes experimentais (`noarena`, `compact`, `nopattern`)
  continuam disponíveis via `CAPPARSE_ORT_SESSION`.
- Modelos: ~32 MB no pacote distribuído (pasta `models/v6` + classificador v5 de ~1 MB) — aceitável para app local-first. Os três arquivos v5 não utilizados pelo preset foram removidos do pacote na M15 (decisão e evidência em §50.5); o classificador v5 permanece porque o preset `PPOCRv6Small` o carrega em runtime.
- O histórico da sessão é somente textual (decisão de produto da M15 para a V0.1) — a melhoria "Histórico de capturas com recuperação de imagem" está no backlog (§38.1) e não foi implementada.
- Os diagnósticos temporários `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` permanecem no código: o fix do black-flash (overlay layered + revelação em dois frames) foi validado manualmente pelo usuário na M15 (ausência de flash preto e de janelas residuais reportada como OK); a remoção dos diagnósticos ainda exige justificativa documentada e autorização.
- O diálogo de erro de captura (falha na construção da sessão de captura) é um **risco residual** da V0.1 (M16-4): o caminho foi inspecionado por código (a guarda `_captureInFlight` é resetada no `catch`, então uma falha não deixa o app bloqueado; o diálogo amigável oferece retry), mas **não há gatilho reproduzível confirmado** para exercitá-lo — nem teste automatizado nem validação manual o cobrem.
- A coleção M7-C é sintética (anti-aliasing em cinza, 96 DPI): não representa capturas reais (ClearType, escalas, DPI ≠ 100%).
- O clone obsoleto `C:\Dev\CapParse` continua existindo em disco com 43 arquivos M7 staged e docs da auditoria — risco de trabalho acidental; arquivá-lo quando o trabalho documental estiver consolidado aqui.
- O OCR a partir do pacote beta.2 embalado (single-file) não pôde ser validado headless na M15 (a captura exige seleção interativa): a validação de campo em computador externo fica a cargo do usuário com o novo pacote.

## 50.8 Fora do escopo atual (explícito)

- Lista completa: `product.md` §12 (non-goals do V0.1) e `AGENTS.md` §35 (funcionalidades futuras).
- Em particular: HDR, planilhas, IA, cloud, histórico persistente, outras plataformas, e qualquer milestone não explicitamente solicitado.

## 50.9 Como iniciar uma nova sessão

1. Ler `AGENTS.md` e esta seção.
2. Trabalhar somente em `C:\Dev\CapParseIntegI`; conferir `git status` / `git log` (HEAD deve ser `df87fdf` ou um descendente, §50.2; o working tree deve estar limpo, exceto pelo preparo da beta.4 em §78, que deve ser preservado integralmente: nenhum `git clean`, `git reset` ou descarte de alterações).
3. Iniciar o contador de imagens da sessão (política de Vision, `AGENTS.md` §39 / §54) em `0`.
4. Executar `dotnet build` e `dotnet test` (suíte atual: 607 testes — última execução registrada em §50.5/§78: 607/607 aprovados em Debug e Release, 0 erros, apenas o aviso preexistente xUnit2020).
5. Trabalhar apenas no milestone atual; não criar commit, tag ou push sem aprovação explícita.
6. Atualizar esta seção ao final da sessão (estado, evidências, pendências).

---

# 51. V0.2 — Fase 1: Fundação de tema e recursos compartilhados

Sessão de implementação da fundação visual da V0.2 (tema claro/escuro, preferência de tema, recursos WPF compartilhados). Sem commit nesta sessão; o trabalho anterior da M16 (M16-1/M16-2/M16-4, 4 arquivos) permanece intacto no working tree e não foi modificado.

## 51.1 Escopo executado

- Sistema de temas claro/escuro com tokens semânticos centralizados;
- Preferência de tema (`System`/`Light`/`Dark`) persistida no `settings.json` existente, com compatibilidade de legado e fallback seguro;
- Detecção do tema de aplicativos do Windows (`AppsUseLightTheme`) com fallback seguro;
- Serviço que aplica o tema aos recursos da aplicação e o troca sem reinício;
- Testes automatizados da lógica nova (resolução, fallback, persistência, troca de dicionários);
- Avaliação de biblioteca de UI WPF (abaixo).

Fora do escopo (preservado): nenhum redesign de janelas, nenhuma mudança no overlay/captura, nenhum ícone `.ico`, nenhuma mudança no pipeline de OCR, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` intactos, versão/metadados de release intactos.

## 51.2 Decisão de estilização: recursos WPF locais, sem biblioteca externa

Candidatas avaliadas (fontes oficiais/atuais):

- **WPF nativo (`ResourceDictionary`)**: zero dependências, controle total da identidade visual, impacto nulo no pacote distribuído.
- **WPF-UI (lepoco/wpfui)**: mantida ativamente (v4.x no NuGet; usada pelo PowerToys; colaboração declarada com a equipe WPF do .NET). Porém ela **reescreve os controles base** (Page, ToggleButton, List, chrome de janela via `FluentWindow`), impõe o design language Fluent da biblioteca e aumenta o pacote — desproporcional para 3 janelas pequenas, e em conflito com a decisão de produto "Modern Fluent **com identidade própria**".
- **MahApps.Metro**: madura (fundação .NET) mas estilo Metro (não Fluent) e chrome de janela próprio; mesma objeção de desproporção.
- **ModernWpf**: temas estilo UWP/WinUI; mesma categoria de objeção.
- **Tema Fluent nativo do WPF**: existe a partir do **.NET 9** (`ThemeMode`); o projeto é **.NET 8** (tecnologia fixada em `AGENTS.md`), e subir o TFM é uma mudança de arquitetura que exige aprovação explícita — fora do escopo desta fase.

**Decisão: recursos WPF locais** (`ResourceDictionary` em `App` + dicionários de tema). Justificativa: o benefício de uma biblioteca (centenas de controles restilizados) não é proporcional ao tamanho real da UI (3 janelas, poucos controles), a decisão de produto pede identidade própria, o app é local-first e o pacote self-contained já tem ~99 MB — nenhuma dependência nova entra na fundação. Reavaliar somente se a V0.2 crescer a superfície de controles o suficiente para justificar.

## 51.3 Arquitetura implementada

```
ThemePreference (Configuration; persistida)      System | Light | Dark
        │  ThemeResolver (puro, fonte injetada)
        ▼
ResolvedTheme (Themes; estado concreto)          Light | Dark
        │  ThemeService.Apply
        ▼
Application.Resources.MergedDictionaries ← Themes/Theme.Light.xaml | Theme.Dark.xaml
```

Novos arquivos:

- `src/CapParse/Configuration/ThemePreference.cs` — enum da preferência (`System`, `Light`, `Dark`).
- `src/CapParse/Themes/ResolvedTheme.cs` — enum do estado resolvido (`Light`, `Dark`).
- `src/CapParse/Themes/ThemeResolver.cs` — resolução pura; a fonte do tema do sistema é injetada (`Func<ResolvedTheme>`), o que torna os testes determinísticos; uma preferência forçada nunca consulta o sistema.
- `src/CapParse/Themes/WindowsSystemTheme.cs` — lê `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` (o valor que o Windows grava para "Apps use light theme"; não existe API dedicada para a preferência de apps, e o atributo dark por janela descreve janelas individuais, não a preferência do sistema). Chave ausente, valor inesperado ou exceção → fallback seguro para `Light` (estado de Windows anteriores ao dark mode). A interpretação do valor bruto (`Interpret`) é pura e testada; a leitura do registro em si depende da máquina e fica na validação manual.
- `src/CapParse/Themes/ThemeService.cs` — resolve a preferência e troca o dicionário de tokens em `Application.Resources.MergedDictionaries`; uma instância única no `App` é o único mecanismo de mudança de tema. A troca re-estiliza ao vivo as janelas que consomem os tokens (sem reinício).
- `src/CapParse/Themes/Theme.Light.xaml` / `Theme.Dark.xaml` — os 16 tokens semânticos (`BackgroundBrush`, `SurfaceBrush`, `SurfaceSecondaryBrush`, `BorderBrush`, `BorderStrongBrush`, `TextPrimaryBrush`, `TextSecondaryBrush`, `TextMutedBrush`, `AccentBrush`, `OnAccentBrush`, `AccentHoverBrush`, `AccentPressedBrush`, `SuccessBrush`, `WarningBrush`, `ErrorBrush`, `FocusBorderBrush`), com os dois dicionários definindo exatamente as mesmas chaves (invariante testada). Os textos atingem contraste WCAG AA (4.5:1) sobre `SurfaceBrush` e `BackgroundBrush` nos dois temas; `OnAccentBrush` atinge 4.5:1 sobre `AccentBrush`.

Alterações:

- `Configuration/AppSettings.cs` — nova propriedade `ThemePreference` (padrão `System`). No arquivo: string `"system"|"light"|"dark"`. Arquivo legado sem a chave → `System` (a única leitura que não muda a aparência de quem atualiza); valor inválido → fallback `System` **sem invalidar o resto do arquivo** (o hotkey e a flag de primeira execução sobrevivem a um valor corrompido de tema). `Version` do arquivo permanece 1 (campo opcional; apps antigos ignoram a chave desconhecida ao ler).
- `App.xaml.cs` — cria o `ThemeService` (resolver com a fonte real do Windows) e aplica `_settings.ThemePreference` no `OnStartup`, antes de qualquer janela ser criada; novo método público `ApplyThemePreference(preference)` — persistir + aplicar — é a única via centralizada para mudar o tema (a fase da `SettingsWindow` chamará este método; nenhum seletor de UI foi construído nesta fase).

## 51.4 Testes

24 novos testes (suíte: 333 → 357):

- `ThemeResolverTests` (5): `System`→claro, `System`→escuro, `Light`/`Dark` forçadas independentes da fonte, fonte nunca consultada para preferência forçada.
- `WindowsSystemThemeTests` (5): interpretação de `AppsUseLightTheme` — 1→claro, 0→escuro, nulo (chave ausente)→claro, 2 e -1 (inválidos)→claro.
- `ThemeServiceTests` (5): `Apply` com luz/escuro forçados e com `System` (fonte injetada) mescla o dicionário correto em `Application.Resources`; uma segunda aplicação substitui o dicionário anterior (nunca dois dicionários de tema coexistem); os dois dicionários definem exatamente os mesmos 16 tokens.
- `AppSettingsTests` (+9): arquivo legado sem a preferência → `System`; round-trip das 3 preferências (valor serializado incluído); valor inválido → fallback `System` preservando hotkey e `FirstRunPresented`; parsing case-insensitive com whitespace.

Nota de teste (WPF fora do app): o host de teste não garante que o esquema `pack:` seja registrado no `UriParser` antes do primeiro uso, como um app WPF real faz no bootstrap. Os `ThemeServiceTests` registram o esquema no construtor estático da classe (a mesma chamada que o WPF faz: `UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1)`) e compartilham uma única `Application` e um único `ThemeService` estáticos — espelhando o app, que tem exatamente um serviço para a vida do processo.

## 51.5 Evidências de build e testes

- `dotnet build` + `dotnet test` em **Debug** — 0 erros, **357/357 aprovados**.
- `dotnet build -c Release` + `dotnet test -c Release` — 0 erros, **357/357 aprovados**.
- Apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`; nenhum aviso novo.
- **Validação manual pendente (usuário)**: comportamento real dos dois temas em execução (o `System` seguindo a preferência do Windows; a troca sem reinício quando o seletor existir na fase das configurações) e a leitura do registro `AppsUseLightTheme` na máquina de teste — a leitura do registro não é coberta por teste automatizado (depende da máquina).

## 51.6 Pendências para as próximas fases da V0.2

- Seletor de tema na `SettingsWindow` (chamará `App.ApplyThemePreference`);
- Migração visual da `MainWindow` (título alinhado à esquerda incluído nessa fase), `SettingsWindow` e `FirstRunWindow` para os tokens;
- Asset `.ico` derivado da identidade visual (fase própria);
- Reavaliação de biblioteca de UI somente se a superfície de controles crescer o suficiente (decisão em §51.2).

# 52. V0.2 — Fase 2: MainWindow integrada ao sistema de temas

Sessão de implementação da integração visual da `MainWindow` com os tokens de tema da Fase 1 (direção Modern Fluent). Sem commit nesta sessão; o trabalho da M16 e da Fase 1 permanece intacto no working tree.

## 52.1 Escopo executado

- `MainWindow` migrada de cores fixas para os tokens semânticos (`DynamicResource` em tudo que responde à troca de tema em tempo de execução);
- Estilos de controle mínimos, definidos **no escopo da janela** (`Window.Resources`) — `SettingsWindow` e `FirstRunWindow` mantêm a aparência atual e serão migradas em fases próprias;
- Estilização de `Button` (neutro + variante de destaque `AccentButtonStyle`), `TextBox` (área somente-leitura), `ListBox`/`ListBoxItem`, `ProgressBar` (indeterminado) e `ScrollBar` (fino, sem botões de seta), com estados normal, hover, pressed, focus (anel substituindo o foco pontilhado do WPF) e disabled;
- Composição modernizada: título alinhado à esquerda (decisão de §51.6), painéis com superfície `SurfaceBrush`, borda `BorderBrush` e cantos arredondados, cabeçalhos de seção (`Resultado`, `Histórico da sessão`), espaçamentos e tipografia consistentes;
- Nenhum novo recurso funcional: apresentação do resultado, histórico de sessão, copiar texto/imagem, salvar imagem, copiar do histórico, feedbacks, estado vazio e indicador de processamento permanecem idênticos (mesmos `x:Name`, mesmos handlers, mesma lógica no code-behind — `MainWindow.xaml.cs` não foi modificado);
- Sem dependências novas (decisão de §51.2 mantida).

## 52.2 Tokens

Os 16 tokens da Fase 1 foram complementados com 3 novos (necessidade real dos estados de interação; presentes nos dois dicionários, mantendo a invariante de chaves idênticas testada em `ThemeServiceTests`):

- `SubtleOverlayBrush` — overlay de hover (light `#1F000000` / dark `#1FFFFFFF`);
- `SubtlePressedBrush` — overlay de pressionado (light `#33000000` / dark `#33FFFFFF`);
- `AccentSubtleBrush` — tinta de seleção de itens de lista (light `#1F2E6BE6` / dark `#3C5B93FF`).

Os overlays são de alpha baixo de propósito: compõem sobre a superfície base (botão neutro, botão de destaque, item de lista) sem exigir uma variante por superfície. Total: 19 tokens por tema.

## 52.3 Arquivos

- `src/CapParse/MainWindow.xaml` — reescrita (tokens + estilos + composição);
- `src/CapParse/Themes/Theme.Light.xaml` / `Theme.Dark.xaml` — 3 tokens novos;
- `tests/CapParse.Tests/ThemeServiceTests.cs` — lista esperada de tokens expandida de 16 para 19.

## 52.4 Decisões de implementação

- **Estilos no escopo da janela**: um dicionário de estilos compartilhado em `App.xaml` restilizaria também `SettingsWindow` e `FirstRunWindow` (fora do escopo desta fase). Em `Window.Resources`, a migração fica contida na `MainWindow`; as outras janelas consomem os mesmos tokens na sua própria fase.
- **Um template de botão para as duas variantes**: o template neutro usa overlay de hover/pressed; a variante de destaque reusa o mesmo template com preenchimento `AccentBrush`/`OnAccentBrush` (o overlay transparente também funciona sobre o preenchimento de destaque).
- **`ScrollBar` fino sem setas**: template próprio com `Track` (`PART_Track`), polegar arredondado `BorderStrongBrush` e o truque clássico do WPF — template vertical rotacionado `-90°` para a orientação horizontal. Rolar continua por roda do mouse; os botões de página da trilha (`PageUp`/`PageDown`) permanecem.
- **`ProgressBar` indeterminado próprio**: trilha `SurfaceSecondaryBrush` e barra `AccentBrush` varrendo a trilha (animação `TranslateTransform`), substituindo o template padrão que usava `SystemColors`.
- **Foco visível**: `FocusVisualStyle` nula nos controles restilizados + anel externo `FocusBorderBrush` no template (botões, itens de lista, áreas de texto).

## 52.5 Evidências de build e testes

- `dotnet build` + `dotnet test` em **Debug** — 0 erros, **357/357 aprovados**.
- `dotnet build -c Release` + `dotnet test -c Release` — 0 erros, **357/357 aprovados**.
- Apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`; nenhum aviso novo.

## 52.6 Validação visual

- **Executável (tema dark, via `System`)**: o build Release atual foi executado na máquina (preferência do usuário: arquivo legado → `System`; `AppsUseLightTheme=0` → dark). Captura da janela em tela (960×560) confirmou por histograma de cores o dicionário dark completo: fundo `1A1D23`, painéis `22262E`, áreas `2A2F39`, bordas `39404C`, texto `F1F3F6`, botão de destaque desabilitado `3C578C` (= `AccentBrush` a 45% sobre a superfície — exato). Nenhum branco de controle sem tema.
- **Render offscreen dos dois temas**: um harness descartável (fora do repositório, `%TEMP%\CapParseThemeHarness`) instanciou o `App` + `ThemeService` reais, forçou cada tema e renderizou a `MainWindow` para PNG (`RenderTargetBitmap` sobre o conteúdo da janela; a janela nunca é exibida, nenhum `OnStartup`, nenhum contato com o `settings.json` do usuário). Histogramas: light → `F3F4F6`/`FFFFFF`/`E9EBEF`/`D6DAE0`/`1A1E24`/`464E58`/destaque desabilitado `A1BCF3` (exato); dark → idêntico ao do executável.
- PNGs de referência: `%TEMP%\capparse-window-dark.png` (executável) e `%TEMP%\capparse-render-light.png` / `%TEMP%\capparse-render-dark.png` (render offscreen).
- **Limitações (não validadas)**: a inspeção visual humana (o agente não vê imagens — os histogramas são a evidência objetiva); os estados interativos (hover, pressed, anel de foco) existem nos templates, mas não foram exercitados por interação real; a troca de tema em tempo de execução pela `SettingsWindow` não existe ainda (seletor pendente).

## 52.7 Pendências para as próximas fases da V0.2

- Seletor de tema na `SettingsWindow` (chamará `App.ApplyThemePreference`) — **concluído na fase 3** (§53);
- Migração visual da `SettingsWindow` (fase 3, §53) e da `FirstRunWindow` (fase 4, §55) para os tokens — **concluídas**;
- Asset `.ico` derivado da identidade visual (fase própria);
- Validação humana dos dois temas e dos estados interativos (hover/foco) no executável.

# 53. V0.2 — Fase 3: SettingsWindow + seletor de tema

Sessão de implementação da migração visual da `SettingsWindow` para os tokens de tema e do seletor de tema (Sistema/Claro/Escuro) com persistência e troca imediata. Sem commit nesta sessão; o trabalho da M16, da Fase 1 e da Fase 2 permanece intacto no working tree.

## 53.1 Escopo executado

- `SettingsWindow` migrada de cores fixas para os tokens semânticos (`DynamicResource` em tudo que responde à troca de tema em tempo de execução); fundo da janela agora `BackgroundBrush` (antes, o branco padrão do WPF);
- Composição em dois painéis com a linguagem visual da `MainWindow` (fase 2): `SurfaceBrush` + `BorderBrush` + cantos arredondados, cabeçalhos de seção (`Atalho de captura`, `Tema`), título alinhado à esquerda;
- Estilos de controle no escopo da janela (`Window.Resources`), espelhando os da `MainWindow`: `Button` (neutro + `AccentButtonStyle` — o botão `Salvar` do estado de confirmação passou a ser o de destaque), `ListBox`/`ListBoxItem` (hover, seleção com tinta `AccentSubtleBrush`, anel de foco, disabled) e `PaneHeaderStyle`;
- Seletor de tema: `ListBox` com três itens (`Sistema` — acompanha o tema do Windows; `Claro` — força o claro; `Escuro` — força o escuro), cada um com nome + descrição curta;
- Ao abrir, o seletor reflete a **preferência persistida** (novo `App.SavedThemePreference`), não o tema resolvido: com preferência `System` num Windows escuro, a seleção exibida continua sendo `Sistema`;
- Ao selecionar, `App.ApplyThemePreference(preference)` persiste e aplica o tema imediatamente (sem reinício), usando o mecanismo existente (`ThemeService`); a fonte de verdade é única (`AppSettings.ThemePreference`);
- A janela de `FirstRunWindow` e o overlay não foram tocados; pipeline de captura/OCR, bandeja, hotkeys e copiar/salvar inalterados (`SettingsWindow.xaml.cs`: toda a lógica do atalho — estados, handlers, recuperação de hotkey — permanece idêntica).

## 53.2 Decisões de implementação

- **`ApplyThemePreference` agora retorna `bool`** (o resultado da gravação do arquivo): a `SettingsWindow` segue exatamente o padrão de erro do fluxo de hotkey — a preferência fica em memória e o tema é aplicado; se o arquivo não pôde ser escrito, um aviso informa que a escolha vale para a sessão e volta ao valor salvo na próxima inicialização. UI, memória e arquivo nunca fingem sucesso de gravação.
- **Mapeamento direto índice↔enum**: os itens do seletor estão na ordem do enum (`System=0, Light=1, Dark=2`), então o `SelectedIndex` é a preferência; o constructor posiciona o seletor atrás de uma flag `_initializing` para que a inicialização não conte como mudança do usuário (nenhuma gravação ao abrir).
- **Estilos no escopo da janela** (mesma decisão da fase 2): nenhum estilo foi extraído para `App.xaml`, de modo a não alterar a aparência de nenhuma outra janela.
- **`ListBox` com rolagem desabilitada**: três itens, sem scrollbar — o template fino da `MainWindow` não é necessário aqui.

## 53.3 Arquivos

- `src/CapParse/SettingsWindow.xaml` — reescrita (tokens + estilos + painel de tema + seletor);
- `src/CapParse/SettingsWindow.xaml.cs` — seletor: leitura da preferência ao abrir, `ThemeSelector_SelectionChanged` (persistir + aplicar + aviso em falha de gravação);
- `src/CapParse/App.xaml.cs` — `ApplyThemePreference` passa a retornar o resultado da persistência; nova propriedade `SavedThemePreference`;
- `tests/CapParse.Tests/ThemeServiceTests.cs` — novo teste: todo `DynamicResource` referenciado pelo `SettingsWindow.xaml` existe nos dois dicionários de tema (invariante da troca ao vivo).

## 53.4 Evidências de build e testes

- `dotnet build` + `dotnet test` em **Debug** — 0 erros, **358/358 aprovados** (357 anteriores + 1 novo).
- `dotnet build -c Release` + `dotnet test -c Release` — 0 erros, **358/358 aprovados**.
- Apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`; nenhum aviso novo.
- Leitura/mapeamento/persistência das três preferências: já coberta pela Fase 1 (`AppSettingsTests` — round-trip, legado, fallback, case-insensitive) e pelo teste novo desta fase (recursos da janela × dicionários).

## 53.5 Validação visual

- **Render offscreen dos dois temas** (harness descartável em `%TEMP%\CapParseThemeHarness`, estendido nesta fase): instanciou o `App` + `ThemeService` reais, forçou cada tema e renderizou a `SettingsWindow` para PNG (`RenderTargetBitmap` sobre o conteúdo; janela nunca exibida, nenhum `OnStartup`, nenhum contato de escrita com o `settings.json` do usuário — hash do arquivo verificado idêntico antes e depois). Histogramas: light → `F3F4F6`/`FFFFFF`/`E9EBEF`/`D6DAE0`/`1A1E24`/`464E58`/`5F6771` + tinta de seleção `E6EDFC` (exata); dark → `1A1D23`/`22262E`/`2A2F39`/`39404C`/`F1F3F6`/`7D8491`/`8B93A0` + `2F405F` (exata). Nenhum branco de controle sem tema.
- **Troca com a janela aberta**: um único `SettingsWindow` renderizado com light, o dicionário trocado para dark ao vivo e renderizado de novo — contagens de pixels idênticas entre os dois renders (mesmo layout, paleta trocada), evidência objetiva de re-tematização sem reinício.
- **Preferência refletida ao abrir**: o seletor exibiu `Sistema` selecionado (a preferência real do arquivo de teste), não o tema resolvido.
- **Estados de seleção por opção**: renders com cada item (0/1/2) selecionado mostram a tinta `AccentSubtleBrush` apenas no item ativo.
- **`MainWindow` preservada**: o render dark continua idêntico à baseline da fase 2 (`1A1D23`/`22262E`/`2A2F39`/`39404C`/`F1F3F6`/`3C578C`).
- PNGs de referência: `%TEMP%\settings-{light,dark}-natural.png`, `%TEMP%\settings-swap-{light,dark}.png`, `%TEMP%\settings-dark-sel{0,1,2}.png`, `%TEMP%\MainWindow-{light,dark}.png`.
- **Limitações (não validadas)**: inspeção visual humana (o agente não vê imagens — os histogramas são a evidência objetiva); estados interativos reais (hover, pressed, anel de foco) não foram exercitados por interação; o fluxo real bandeja → `Configurações` no executável e a gravação efetiva do arquivo ao trocar a preferência não foram exercitados nesta sessão (o harness é somente-leitura por construção; o mecanismo de gravação é o mesmo `AppSettings.TrySave` coberto por teste).

## 53.6 Pendências para as próximas fases da V0.2

- Migração visual da `FirstRunWindow` para os tokens (mesma abordagem) — **concluída na fase 4** (§55);
- Asset `.ico` derivado da identidade visual (fase própria);
- Validação humana dos dois temas, dos estados interativos (hover/foco) e do seletor no executável.

---

# 54. Política permanente: Vision do agente de desenvolvimento

Política permanente para as sessões do agente de desenvolvimento (Pi Coding Agent com Swift 1.5 Qwen 3.8-27B via NInfer, com Vision habilitada). Aplica-se a todas as sessões a partir desta, independentemente do milestone. O resumo curto está em `AGENTS.md` §39; esta seção é a fonte autoritativa dos detalhes operacionais.

## 54.1 Escopo da política

Vision está **permitido e incentivado quando traz valor real à tarefa**.

Casos recomendados:

- inspecionar capturas de tela da `MainWindow`, `SettingsWindow`, `FirstRunWindow` e do overlay;
- avaliar hierarquia visual, alinhamento, espaçamento, legibilidade, contraste e consistência;
- comparar resultados visuais de Light e Dark;
- verificar visualmente estados e problemas de interface que testes automatizados ou análise de pixels não conseguem avaliar adequadamente.

O agente usa Vision livremente dentro do limite estabelecido, sem pedir autorização para cada imagem.

Vision não é obrigatório em tarefas puramente lógicas, documentais ou de backend quando imagens não acrescentam informação útil.

## 54.2 Limite rígido: 12 imagens por sessão

**O agente pode inspecionar no máximo 12 imagens por sessão de trabalho. Nunca ultrapasse esse limite.**

Regras operacionais:

1. Comece cada nova sessão com contador de imagens em `0`.
2. Antes de enviar qualquer imagem para análise, confira o contador.
3. Incremente o contador quando uma imagem for enviada para análise.
4. Ao chegar a 12, interrompa toda inspeção visual adicional naquela sessão.
5. Não contorne o limite agrupando imagens, usando mosaicos, spritesheets, colagens ou múltiplas imagens em um único envio. Conte as imagens-fonte distintas que compõem o material visual enviado.
6. Não reinicie o contador durante a mesma sessão por compactação de contexto, mudança de tarefa, troca de modelo ou reinicialização do agente.
7. Somente uma sessão de trabalho realmente nova inicia um novo contador.

Contagem: cada imagem distinta enviada ao modelo para análise visual conta 1. Se a mesma imagem for enviada novamente para uma nova análise, conte novamente, de forma conservadora. Imagens apenas geradas ou salvas localmente, que nunca tenham sido enviadas ao modelo, não contam.

O teto de 12 é deliberadamente inferior ao limite de 16 imagens que o usuário informa para o Qwen 3.8-27B: a compatibilidade desse limite do modelo com Swift 1.5 não está comprovada, então a regra não depende dela. O teto de 12 do projeto é a restrição operacional autoritativa.

## 54.3 Uso eficiente

Além do teto:

- Prefira inspecionar imagens representativas, de alto valor diagnóstico.
- Evite capturar novamente a mesma janela sem uma mudança visual relevante.
- Não entre em ciclos repetidos de analisar, capturar e analisar sem uma hipótese ou objetivo concreto.
- Agrupe a inspeção visual por etapa quando possível, respeitando o limite por imagem-fonte.
- Use testes automatizados, logs, diffs, acessibilidade, análise de cores e histogramas como evidências complementares.
- Se não for possível usar Vision ou transmitir imagens ao modelo, declare essa limitação explicitamente. Nunca afirme ter feito uma inspeção visual que não aconteceu.
- Não considere um histograma de pixels equivalente à avaliação visual humana/modelada de espaçamento, composição e qualidade estética.

## 54.4 Aplicação nas próximas tarefas

Quando a tarefa envolver interface gráfica, o agente deve considerar proativamente a inspeção visual, reservando imagens para:

1. estado inicial relevante;
2. resultado implementado;
3. comparação entre temas ou estados, se necessário;
4. regressões visuais importantes.

A quantidade efetivamente utilizada deve ser proporcional à complexidade. Não é necessário consumir as 12 imagens em toda sessão.

## 54.5 Relação com os registros anteriores

As notas de sessões anteriores que registram "o agente não vê imagens" (ex.: §52.6 e §53.5) descrevem sessões em que a capacidade de Vision não estava habilitada. Elas são registro histórico, não regra permanente. A partir desta política, a inspeção visual está disponível ao agente dentro do limite de 12 imagens por sessão.

---

# 55. V0.2 — Fase 4: Modernização visual da FirstRunWindow

Sessão de implementação da migração visual da `FirstRunWindow` para os tokens de tema (direção Modern Fluent), a última das três janelas a ser modernizada. Sem commit nesta sessão; o trabalho da M16 e das fases 1–3 da V0.2 permanece intacto no working tree.

## 55.1 Escopo executado

- `FirstRunWindow` migrada de cores padrão do WPF (fundo branco, texto preto, botão com chrome clássico) para os tokens semânticos (`DynamicResource` em tudo que responde à troca de tema em tempo de execução); fundo da janela agora `BackgroundBrush`;
- Composição alinhada à linguagem visual da `MainWindow` (fase 2) e da `SettingsWindow` (fase 3): título alinhado à esquerda (20/SemiBold/`TextPrimaryBrush`), conteúdo em um único painel (`SurfaceBrush` + `BorderBrush` + cantos arredondados, respiro interno 16), margem da grade 20 (antes 28);
- Tipografia do corpo em 13 pt com hierarquia: a frase de propósito em `TextPrimaryBrush`; as linhas de instrução (como capturar — incluída a linha dinâmica `HowToCaptureText` — e o que acontece depois) em `TextSecondaryBrush`;
- Estilos de controle no escopo da janela (`Window.Resources`), espelhando os das outras duas janelas: `Button` (neutro + `AccentButtonStyle`) — o botão `Começar` (única ação primária da janela) passou a ser o de destaque, como o `Salvar` da `SettingsWindow`;
- Comportamento funcional intacto: mesmo título/janela (520×300, `NoResize`, fora da taskbar, centralizada), mesmo `StartButton` (`x:Name`, `Click=StartButton_Click`, `IsDefault=True`, `MinWidth=130`), mesma `HowToCaptureText` preenchida no constructor, mesmo fechamento pelo botão ou pelo close; `FirstRunWindow.xaml.cs` **não foi modificado**;
- Nenhum novo recurso global: os estilos permanecem no escopo da janela (mesma decisão das fases 2–3) e os tokens consumidos são exatamente os 19 compartilhados — nenhum dicionário ou paleta nova.

## 55.2 Arquivos

- `src/CapParse/FirstRunWindow.xaml` — reescrita (tokens + estilos no escopo da janela + painel de conteúdo);
- `tests/CapParse.Tests/ThemeServiceTests.cs` — novo teste: todo `DynamicResource` referenciado pelo `FirstRunWindow.xaml` existe nos dois dicionários de tema (o auxiliar de leitura do XAML foi generalizado para os dois testes de janela);
- `docs/development.md` — este registro + atualização da continuidade (§50).

Fora de escopo (preservado): `FirstRunWindow.xaml.cs`, `App.xaml.cs`, os dicionários de tema, `MainWindow`, `SettingsWindow`, overlay/captura, OCR, tray, hotkeys, `settings.json` do usuário, metadados de versão.

## 55.3 Decisões de implementação

- **Painel único, sem cabeçalho de seção**: a `FirstRunWindow` tem uma única seção (a apresentação), então o título da janela faz o papel de cabeçalho — o painel não repete um `PaneHeader`; mantém a apresentação curta e simples que o `ui.md` §23 exige.
- **Botão de destaque**: `Começar` é a única ação primária da janela (e a que encerra a apresentação) — usa `AccentButtonStyle`, o mesmo tratamento dado à ação primária das outras janelas; `MinWidth=130` preservado (geometria validada na M14).
- **Linhas de instrução em `TextSecondaryBrush`**: hierarquia propósito → detalhes, coerente com o uso de `TextSecondaryBrush` para textos complementares nas outras janelas; contraste WCAG AA mantido (tokens já validados na fase 1).

## 55.4 Evidências de build e testes

- `dotnet build` + `dotnet test` em **Debug** — 0 erros, **359/359 aprovados** (358 anteriores + 1 novo).
- `dotnet build -c Release` + `dotnet test -c Release` — 0 erros, **359/359 aprovados**.
- Apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`; nenhum aviso novo.
- `git diff --check` sem erros; diff revisado — apenas `FirstRunWindow.xaml` (arquivos rastreados) e `ThemeServiceTests.cs` (arquivo não rastreado das fases 1–3) mudaram nesta sessão; o trabalho local de M16 e das fases 1–3 permanece intacto.

## 55.5 Validação visual

- **Render offscreen dos dois temas** (harness descartável em `%TEMP%\CapParseThemeHarness`, estendido nesta fase com os modos `firstrun` e `firstrun-swap`): instanciou o `App` + `ThemeService` reais, forçou cada tema e renderizou a `FirstRunWindow` para PNG (520×300; janela nunca exibida, nenhum `OnStartup`). Histogramas: light → `FFFFFF`/`F3F4F6`/`E8EAED`/`D6DAE0`/`1A1E24`/`464E58` + acento `2E6BE6` (exatos); dark → `22262E`/`1A1D23`/`252A33`/`39404C`/`F1F3F6`/`B9C0CA` + acento `5B93FF` (exatos). Nenhum controle sem tema (sem preto/branco padrão do WPF nos renders).
- **Troca com a janela aberta**: um único `FirstRunWindow` renderizado com light, o dicionário trocado para dark ao vivo e renderizado de novo — contagens de pixels idênticas entre os dois renders (mesmo layout, paleta trocada), evidência objetiva de re-tematização sem reinício.
- **Geometria invariante**: bounding box do botão de destaque medida no render — `x=37, y=232, 130×31` nos dois temas (37 = margem 20 + borda 1 + respiro 16 do painel; 130 = `MinWidth` preservado da M14).
- **Regressão do harness**: o modo `swap` da fase 3, refatorado nesta fase, continua produzindo renders idênticos às baselines (`settings-swap` ≡ `settings-*-natural` por tamanho de arquivo e paleta).
- **`settings.json` do usuário intocado**: SHA-256 idêntico antes e depois de todos os runs do harness (o harness é somente-leitura por construção).
- PNGs de referência: `%TEMP%\firstrun-{light,dark}.png`, `%TEMP%\firstrun-swap-{light,dark}.png`.
- **Limitações (não validadas)**: **a inspeção visual por Vision não pôde ser realizada nesta sessão** — o modelo da sessão (`swift-1.5-qwen3.8-27b` via `ninfer-swift`) não aceita imagens; conforme a política (`AGENTS.md` §39 / §54), isso é declarado explicitamente e os histogramas/medições acima são evidência objetiva complementar, **não** substituto da avaliação visual de espaçamento/composição; estados interativos reais (hover, pressed, anel de foco) não foram exercitados por interação; o fluxo real de primeira execução no executável (flag re-armada, janela exibida) não foi exercitado nesta sessão — a validação manual do usuário permanece pendente.

## 55.6 Pendências para as próximas fases da V0.2

- Asset `.ico` derivado da identidade visual (fase própria);
- Validação humana dos dois temas, dos estados interativos (hover/foco), do seletor e da apresentação de primeira execução no executável (usuário);
- Commit do trabalho local (M16 + V0.2 fases 1–4) com aprovação explícita do usuário.

---

# 56. V0.2 — Fase 5: Modernização visual do overlay de captura

Sessão de implementação da modernização visual do overlay de captura (direção Modern Fluent), a última superfície visual da V0.2. Sem commit nesta sessão; o trabalho da M16 e das fases 1–4 da V0.2 permanece intacto no working tree.

## 56.1 Escopo executado

- **Destaque da seleção por corte do escurecimento**: a camada de escurecimento passou de um `Rectangle` de tinta preta uniforme para um `Path` cuja geometria (`GeometryGroup` com `FillRule.EvenOdd`) cobre a superfície inteira e carrega um furo exatamente sobre a seleção — a área selecionada exibe o conteúdo congelado a **brilho pleno** (o destaque), e o restante continua escurecido. O tratamento anterior (seleção escurecida como o resto + preenchimento branco a 10%) deixava a área de seleção praticamente indistinguível do entorno;
- **Borda da seleção em acento**: a borda de 1px branco fixo (invisível sobre conteúdo claro) foi substituída por uma borda de 2px na cor de acento do tema ativo (`AccentBrush` — `#2E6BE6` claro / `#5B93FF` escuro), consistente com a identidade das janelas modernizadas nas fases 2–4;
- **Escurecimento por tema**: novo token semântico `OverlayDimBrush` nos dois dicionários (light `#80000000` = 50% preto, como antes; dark `#66000000` = 40% preto — em telas já escuras o escurecimento de 50% esmagava o conteúdo congelado; o valor menor mantém "congelado, mas reconhecível" nos dois temas);
- **Tokens do tema no overlay**: o overlay é composto em código (não XAML), então os pincéis são resolvidos em `Application.Current.TryFindResource` na criação da janela (o overlay é criado por captura, portanto sempre reflete o tema ativo no início da captura), com fallback fixo (light) para ambientes sem `Application` (harnesses de teste);
- Testes: 4 novos puros de geometria do escurecimento + token incluído na invariante dos dicionários (`ThemeServiceTests`);
- **Preservado (verificado no diff)**: a revelação em dois frames (fix do flash preto — `RevealOnNextRenderFrame`/`OnRevealRendering`/`WaitForFirstRenderAsync`), o congelamento de tela, a captura `BitBlt`, as coordenadas físicas/DIP, a seleção (incluindo a que cruza monitores), o cancelamento por `Esc`, o DPI/multi-monitor, os diagnósticos `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` e toda a lógica de construção assíncrona da sessão.

## 56.2 Arquivos

- `src/CapParse/UI/MonitorOverlayWindow.cs` — camada de escurecimento virou `Path` com geometria de furo (`BuildDimGeometry`, função pura testável), borda da seleção em `AccentBrush` 2px, resolução de tokens com fallback, construtor sem parâmetros;
- `src/CapParse/UI/FrozenOverlaySession.cs` — apenas a remoção da constante `DimOpacity` e o construtor sem parâmetros (nada mais);
- `src/CapParse/Themes/Theme.Light.xaml` / `Theme.Dark.xaml` — token `OverlayDimBrush` (ambos, mantendo a invariante de chaves idênticas);
- `tests/CapParse.Tests/MonitorOverlayWindowTests.cs` — novo (4 testes de `BuildDimGeometry`);
- `tests/CapParse.Tests/ThemeServiceTests.cs` — `OverlayDimBrush` na lista de tokens esperados (19 → 20 por tema);
- `docs/development.md` — este registro + atualização da continuidade (§50).

Fora de escopo (preservado): texto/instruções/chips no overlay (o overlay continua sem nenhum texto), janelas, OCR, tray, hotkeys, `settings.json` do usuário, metadados de versão, dependências.

## 56.3 Decisões de implementação

- **Corte no escurecimento (e não apenas uma borda melhor)**: a linha de produto da V0.2 pede "escurecimento com área selecionada destacada"; o destaque mais claro e minimalista possível é mostrar a própria tela congelada a brilho pleno dentro da seleção (o padrão dos snipping tools modernos). Não adiciona texto nem controles — apenas realoca a tinta do escurecimento.
- **`GeometryGroup` + `RectangleGeometry`**: o primitivo WPF para "grupo de geometrias com regra de preenchimento" (o `PathFigureCollection` do `PathGeometry` só aceita `PathFigure`, o que exigiria construir segmentos manualmente); o `Path` aceita qualquer `Geometry` como `Data`.
- **Geometria definida em `SetFrozenImage`**: a sessão dimensiona a janela (`Width`/`Height` em DIPs) antes de criar a imagem do monitor, então a superfície completa do escurecimento é conhecida nesse ponto e a primeira frame apresentada já contém imagem + escurecimento (a segurança da revelação em dois frames é a mesma de antes: até a revelação a superfície é transparente — imagem ausente e geometria nula não pintam nada).
- **Resolução de tokens na criação, não `DynamicResource`**: o overlay vive segundos (uma captura) e é recriado a cada captura; `DynamicResource` não se aplica a pincéis criados em código, e a resolução única no construtor é suficiente e mais simples.
- **Fallback fixo**: sem `Application` (harnesses), o overlay usa os valores do tema light — o caminho é exercitado pelos testes de vazamento (que constroem janelas reais sem `Application`).

## 56.4 Evidências de build e testes

- `dotnet build` + `dotnet test` em **Debug** — 0 erros, **363/363 aprovados** (359 anteriores + 4 novos); em **Release** — 0 erros, **363/363 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo.
- `git diff --check` sem erros; diff revisado: apenas os arquivos da §56.2 mudaram nesta sessão; o trabalho local de M16 e das fases 1–4 permanece intacto.

## 56.5 Validação visual (Vision validado nesta sessão — 11/12 imagens usadas)

- **Verificação prática do Vision**: imagem de teste gerada e inspecionada com sucesso na sessão (1 imagem) — a política de §54 se aplica plenamente a partir desta sessão.
- **Overlay real (executável, tema dark)** — o executável Release atual foi dirigido por um harness descartável (`SendInput`: hotkey `Ctrl+Shift+X` + arrasto sintético + `CopyFromScreen` do monitor primário; o `settings.json` do usuário não foi tocado — SHA-256 idêntico antes/depois):
  - **antes** (build anterior): repouso = desktop congelado escurecido a 50%, conteúdo reconhecível; seleção = borda branca de 1px + preenchimento branco a 10% sobre conteúdo **escurecido como o resto** — destaque fraco;
  - **depois** (build novo): repouso = escurecimento dark de 40% — o wallpaper congelado ficou visivelmente **mais reconhecível** (rosto, lanterna e detalhes do chapéu); seleção = **área a brilho pleno** (corte no escurecimento) com **borda de acento azul de 2px** — destaque nítido em ambos os estados;
  - em todos os checkpoints o processo do app estava vivo; o encerramento foi limpo; nenhum flash preto nem janela residual nos frames capturados;
- **Renders offscreen dos dois temas** (harness estendido com o modo `overlay`, imagem de desktop sintética): light — antes: escurecimento uniforme 50% + borda branca fina; depois: corte de brilho pleno + borda de acento `#2E6BE6` (nítida até sobre o painel branco do sample — o pior caso da borda branca anterior); dark — depois: corte + borda `#5B93FF` sobre escurecimento 40%.
- PNGs de referência: `%TEMP%\overlay-{before,after}-{rest,drag,result}.png` (executável, monitor primário 2560×1440) e `%TEMP%\overlay-{before,after}-{light,dark}-{idle,select}.png` (harness offscreen 960×540).
- **Limitações (não validadas)**: o driver sintético de mouse não produziu a seleção exata enviada (o retângulo visível apareceu deslocado/estreito e a seleção final resultou em cancelamento — a janela principal terminou ociosa, sem OCR) — artefato do driver (`SendInput` em monitor 133% + semântica de ativação de clique do WPF), **não** um defeito do aplicativo: a seleção real (incluindo multi-monitor/DPI) foi validada pelo usuário na M15; o tema light no overlay não foi exercitado no executável (preferência do usuário `System`→dark; alterar o `settings.json` é proibido) — coberto pelo render offscreen; o flash preto não foi validado por gravação de vídeo — a garantia continua sendo a lógica de revelação em dois frames **inalterada** (verificada no diff) + a ausência de flash nos frames capturados após a revelação; a validação humana do overlay (repouso/seleção/multi-monitor) permanece pendente com o usuário.

## 56.6 Pendências para as próximas fases da V0.2

- Asset `.ico` derivado da identidade visual (fase própria);
- Validação humana dos dois temas, dos estados interativos (hover/foco), do seletor, da primeira execução e do overlay no executável (usuário);
- ~~Commit do trabalho local (M16 + V0.2 fases 1–5) com aprovação explícita do usuário~~ — **publicado** em `04c293f`, `1df2a45`, `5a8446e` e `bdfde50` (2026-10-14).

## 57. P1 — Reconstrução de espaços no OCR + diagnóstico de memória (sessão 2026-10-14)

Sessão registrada como trabalho local na época; o resultado foi
**publicado** em `9faccef` (feat: reconstruct OCR line spaces from word boxes),
em `main`/`origin/main` (2026-10-14). Os registros abaixo preservam o estado
da sessão; o estado Git atual está em §50.2.

### 57.1 O que foi feito

- **P1 (espaços no OCR)**: o `RapidOcrEngine` passa a rodar com
  `ReturnWordBox=true` e reconstrói o texto de cada linha a partir das
  caixas de palavra com uma regra conservadora por união: o texto do
  modelo é a base (seus espaços preservados exatamente); um espaço é
  adicionado num limite entre boxes **apenas** quando o modelo não
  reportou espaço e o vão horizontal excede `0.5 × altura` (acima do
  intervalo de tiling medido no engine 4.2.0); fallback ao texto do
  modelo quando os boxes ausentam/falham ou não alinham com o texto;
  espaços de borda descartados. `OcrResult.Text` passa a ser o join dos
  blocos (contrato público inalterado). Detalhe técnico completo em
  `docs/ocr-integration.md` §11.
- **Descoberta central**: a heurística de referência MewuAI
  (`gap > 0.22 × altura`) foi implementada, medida e **rejeitada** —
  regressão total no M7-C (CER 0,069 → 0,107; exato 6/15 → 0/15), porque
  o RapidOcrNet 4.2.0 **tileia** as caixas de palavra/caractere (vanos de
  1–2 px em espaços reais de 8–10 px; indistinguíveis de vanos internos de
  token). O MewuAI usa o pacote 4.1.0 e consome as caixas para layout de
  seleção (glifos), não para reconstrução de texto — a regra não se
  transfere.
- **Resultado M7-C** (mesma coleção/referências; Debug ≈ Release):
  CER bruto 0,069 → **0,058**; CER frouxo 0,052 → 0,052; exato bruto
  6/15 → **8/15** (multi-line agora exatos brutos); exato frouxo
  10/15 → 10/15; inserções 14 → 1 (espaços de borda); **nenhum caso
  piorou**. Os baseline reports foram preservados em
  `tests/CapParse.Tests/TestData/Ocr/reports/baseline/`; os relatórios
  gerados pós-P1 estão em `reports/evaluation-{Debug,Release}.md`
  (working tree).
- **Diagnóstico de memória** (sem alterar a configuração do ONNX):
  WorkingSet 72 → 140 MB (init) → pico ~2,08 GB (1ª inferência, depois
  **plano** nas 17 inferências) → ~262 MB após `Dispose`. Hipótese
  dominante: **arena de CPU do ONNX** (`EnableCpuMemArena=true` via
  `InitModels(models)` com `SessionOptions` padrão), retida pelo lifetime
  da sessão — o app mantém o engine vivo por inteiro, explicando os
  1,2–1,4 GB em uso. Ranking de hipóteses + plano do experimento A/B
  (`EnableCpuMemArena=false; EnableMemoryPattern=false`, opt-in por
  env var, 3 repetições, processo limpo, Release) em
  `docs/ocr-integration.md` §11.4. **A configuração de produção não foi
  tocada nesta sessão.**

### 57.2 Arquivos

- `src/CapParse/OCR/RapidOcrEngine.cs` — `ReturnWordBox=true`;
  `ReconstructLineText` + helpers (`GapSpaceBetween`, `WordBoxRectangle`,
  `StripSpaces`, `IndexOfWordAt`); `MapResult` deriva `Text` dos blocos.
- `src/CapParse/OCR/OcrResult.cs` — apenas doc de `Text`.
- `tests/CapParse.Tests/WordTextReconstructionTests.cs` — novo (26 testes).
- `tests/CapParse.Tests/OcrResultMappingTests.cs` — 1 teste atualizado
  (contrato `Text` derivado dos blocos).
- `tests/CapParse.Tests/TestData/Ocr/reports/baseline/` — novos (baseline
  preservado); `reports/evaluation-{Debug,Release}.md` — regenerados pelo
  harness pós-P1.
- `docs/ocr-integration.md` — nova seção 11 (P1 completa);
  `docs/development.md` — este registro.

### 57.3 Evidências

- `dotnet build` + `dotnet test` **Debug**: 0 erros, **387/387**
  (361 pré-existentes + 26 novos); **Release**: 0 erros, **387/387**;
  apenas o aviso preexistente xUnit2020 (`OcrCollectionGeneratorTests`).
- Harness M7-C (`CAPPARSE_OCR_EVAL=1`): 1/1 em Debug e Release, antes e
  depois; tabela antes/depois em `docs/ocr-integration.md` §11.3.
- Probe descartável (`C:\Dev\temp\wordbox-probe`, fora do repo) mediu as
  caixas reais do engine sobre a coleção — base da descoberta de tiling
  (§57.1); os probes em `C:\Dev\temp\rapidocr-probe` e
  `C:\Dev\temp\wordbox-probe` podem ser apagados.

### 57.4 Pendências

- ~~**Commit** do trabalho local~~ — **publicado** em `9faccef` (2026-10-14).
- Validação humana de capturas reais (a coleção sintética não representa
  ClearType/escala real — limite documentado em `ocr-integration.md` §10.5
  e §11.3).
- (O experimento A/B de memória da §11.4 foi executado na sessão §58.)

---

## 58. Experimento A/B de memória do ONNX Runtime (sessão 2026-10-14)

Sessão registrada como trabalho local na época; o resultado foi
**publicado** em `e307ac8` (feat: add ONNX Runtime session-variant memory
A/B evaluation), em `main`/`origin/main` (2026-10-14). Sessão dedicada à
investigação de memória; a reconstrução de espaços da P1 foi preservada
intacta. O estado Git atual está em §50.2.

### 58.1 O que foi feito

- **Fase A (API real):** confirmou por decompilação (ilspycmd) da DLL de
  RapidOcrNet 4.2.0 e do ONNX Runtime 1.29.0 que `InitModels(models)` usa
  `GetDefaultSessionOptions()` (arena e padrão de memória habilitados pelo
  native); existe a sobrecarga `InitModels(models, SessionOptions)`; o
  `SessionOptions` é de propriedade do chamador e o `InferenceSession` lê só o
  handle no create (descarte pós-init seguro — mesmo padrão dos overloads
  `numThread` da própria lib e do MewuAI). Os campos-cacha do wrapper
  (`_enableCpuMemArena`/`_enableMemoryPattern`) inicializam em `true` (como o
  native), então `= false` no initializer efetiva o disable nativo.
- **Variante opt-in:** `CAPPARSE_ORT_SESSION` no construtor do
  `RapidOcrEngine` (resolvida **antes** das sessões): `compact` (ambas off),
  `noarena` (só arena off), `nopattern` (só padrão off); ausente/outra =
  `default` (produção, inalterada). As variantes partem de
  `GetDefaultSessionOptions()` e desabilitam só a(s) opção(ões) do alvo.
- **Instrumentação do harness:** Working Set **e** memória privada em todos os
  pontos + snapshot após a 1ª inferência; variante efetiva gravada no
  relatório; variante não-default grava em `evaluation-<Config>-<variante>.md`
  (não sobrepõe o relatório de produção).
- **Execução:** 12 processos `dotnet test -c Release` limpos (4 variantes × 3
  repetições). Resultado: a **arena de CPU é a causa dominante** — só
  desabilitá-la (C) já leva o pico de ~2,1 GB para ~0,47 GB e o platô de
  ~2,0 GB para ~0,40 GB (≈ B, ambas off); o padrão de memória (D) é secundário
  (−42%). Custo de latência: C ~+2,5%, B ~+16%, D ~0. Qualidade byte-idêntica
  nas 12 execuções. Recomendação (sujeita ao usuário): desabilitar
  `EnableCpuMemArena` (variante C).

### 58.2 Arquivos

- `src/CapParse/OCR/RapidOcrEngine.cs` — enum `OrtSessionVariant`,
  `ResolveSessionVariant`, `SessionVariant`, construtor com seleção opt-in e
  descarte do `SessionOptions`.
- `tests/CapParse.Tests/OcrQualityEvaluationTests.cs` — métricas de Working
  Set + privada + pós-1ª-inferência, variante no relatório, filename por
  variante.
- `tests/CapParse.Tests/OrtSessionVariantTests.cs` — novo (testes puros da
  seleção de variante, sem estado global).
- `tests/CapParse.Tests/TestData/Ocr/reports/memory-ab/` — 12 relatórios por
  execução + `COMPARISON.md` (relatório do A/B) + `p1-{Debug,Release}.md`
  (relatórios P1 preservados).
- `docs/ocr-integration.md` — §11.4 atualizado com a execução e o resultado
  (hipótese da arena confirmada);
- `docs/development.md` — este registro.

### 58.3 Evidências

- `dotnet build` + `dotnet test` **Debug** e **Release**: 0 erros,
  **402/402** (398 após a P1 + 4 novos da seleção de variante); apenas o
  aviso preexistente xUnit2020.
- 12 execuções do harness em processo limpo (Relatório:
  `reports/memory-ab/COMPARISON.md`).
- Produção inalterada: sem a variável, o caminho é `InitModels(models)`
  (variante `default`), idêntico ao anterior.

### 58.4 Pendências

- **Decisão do usuário:** adotar a variante C (recomendada) ou B como padrão
  de produção, ou manter o padrão e encerrar. Nenhuma mudança de produção
  nesta sessão. **Desfecho: decisão tomada na sessão §59 — a variante C
  (`noarena`) foi promovida a padrão de produção.**
- ~~**Commit** de todo o trabalho local (P1 + experimento de memória)~~ —
  **publicado** em `9faccef`/`e307ac8` (2026-10-14).
- Validação em capturas reais (o ganho medido foi na coleção sintética; o
  mecanismo é o mesmo, os absolutos mudam).

---

## 59. Promoção da variante `noarena` para o padrão de produção (sessão 2026-10-14)

Sessão registrada como trabalho local na época; o resultado foi
**publicado** em `051493d` (feat: promote noarena OCR session options to the
production default), em `main`/`origin/main` (2026-10-14) — HEAD publicado da
linha principal na consolidação M16-6. O estado Git atual está em §50.2.

### 59.1 O que foi feito

- **Decisão do usuário:** promover a variante `noarena`
  (`EnableCpuMemArena=false`, `EnableMemoryPattern=true`) para o padrão de
  produção, com base no experimento A/B (§58 / `ocr-integration.md` §11.4.1).
  A variante `compact` **não** foi promovida (sem ganho de memória relevante
  extra e custo de latência ~16%).
- **`RapidOcrEngine`:** o construtor aplica agora as opções de memória de
  forma **explícita para todas as variantes** (`MemoryOptionsFor`/
  `ApplyVariantOptions`, funções internas puras e testadas): o padrão passa a
  inicializar as sessões com arena desabilitada e padrão de memória
  habilitado — a mesma configuração da variante `noarena`. O caminho antigo
  do padrão (`InitModels(models)` sem opções, arena habilitada pelo default da
  biblioteca) foi eliminado; não existe mais divergência entre o nome da
  variante e as opções efetivas. O `SessionOptions` continua de propriedade do
  chamador e é descartado após a criação das sessões; lazy init, tratamento de
  erros e ciclo de vida inalterados. A heurística P1 de reconstrução de
  espaços, os thresholds do OCR e o formato dos resultados não foram tocados.
- **Harness M7-C:** o relatório agora grava as opções efetivas
  (`EnableCpuMemArena`/`EnableMemoryPattern`) no cabeçalho — cada relatório
  se auto-descreve. As execuções do padrão antigo (arena habilitada) foram
  arquivadas em `reports/memory-ab/prepromotion-{Debug,Release}.md` antes da
  regeneração; os novos `evaluation-{Debug,Release}.md` refletem o novo
  padrão.
- **Testes:** `OrtSessionVariantTests` passou a cobrir também o mapeamento
  variante → opções (função pura + aplicação sobre `SessionOptions` real, sem
  modelo): padrão ≡ `noarena`, `compact` ambas off, `nopattern` só pattern
  off, fallback previsível para ausente/vazio/inválido, sem estado global.
- **Documentação:** `ocr-integration.md` §11.6 (promoção, tabela de
  variantes, preservação de relatórios, como reproduzir); §50.7 atualizado.

### 59.2 Evidências

- `dotnet build` + `dotnet test` **Debug** e **Release**: 0 erros,
  **411/411** em cada configuração (402 após o A/B + 9 novos do mapeamento de
  opções); apenas o aviso preexistente xUnit2020.
- Harness M7-C com o novo padrão, processos limpos: **Release** — CER bruto
  0,058, frouxo 0,052, distância 65, exato 8/15 (frouxo 10/15), pico
  468,1 MB (WS) / 408,9 MB (privada), mediana 832,5 ms; **Debug** — mesmas
  métricas de qualidade, pico 467,9 / 409,6 MB, mediana 832,7 ms. Texto
  reconhecido **byte-idêntico** aos relatórios pré-promoção nos dois casos.
- Execução `CAPPARSE_ORT_SESSION=noarena` (Release): mesmas opções, qualidade
  e texto que o padrão — equivalência end-to-end confirmada.

### 59.3 Pendências

- ~~**Commit** de todo o trabalho local (P1 + experimento A/B + promoção)~~ —
  **publicado** em `051493d` (2026-10-14).
- Validação manual da aplicação — **realizada pelo usuário** após a
  publicação (inicialização, primeira captura e OCR, capturas sucessivas,
  cópia de texto e imagem, salvamento de imagens e encerramento). O subitem de
  consumo de memória após aquecimento foi coberto pelas medições do
  experimento A/B (§58.1: pico ~0,47 GB e platô ~0,40 GB em Working Set), sem
  medição manual adicional registrada.

---

# 60. V0.2 — Refinamentos da Settings e botão de acesso na MainWindow (sessão atual)

Sessão de refinamento da V0.2, a partir do HEAD publicado `9d56b8e` (working
tree limpo ao iniciar). Concluída com a validação manual do usuário no
executável e a publicação em `9256ec7` (push para `origin/main`).

## 60.1 Escopo executado

- **Botão de Configurações na `MainWindow`**: botão quadrado discreto (32×32) no canto superior direito da linha de título, com o título mantido à esquerda e o restante do layout preservado. Usa o template de botão neutro já existente (estilo `IconButtonStyle` derivado do estilo `Button` da janela — herda os estados hover/pressed/anel de foco), sem preenchimento próprio (overlay sutil nos estados interativos) e tinta `TextSecondaryBrush`; glifo de engrenagem U+E713 em `Segoe Fluent Icons` (Windows 11) com fallback por glifo para `Segoe MDL2 Assets` (Windows 10) — as duas fontes carregam o mesmo glifo; `ToolTip="Configurações"` + `AutomationProperties.Name="Configurações"`; acessível por Tab e acionável por Enter/Espaço (botão nativo WPF, `IsTabStop` padrão).
- **Mesma entrada do tray**: o clique chama `App.ShowSettings()` — o mesmo método do menu do tray, agora `internal` (a menor mudança de visibilidade que permite o handler da `MainWindow`, mesma assembly); nenhuma nova lógica de ciclo de vida, nenhuma segunda instância de `SettingsWindow` (uma janela já aberta é ativada; o estado não é relido).
- **Comentário de `ShowSettings()` corrigido**: descreve o comportamento real (ativa a janela já aberta; não recria e não relê o estado) — o comentário anterior afirmava que a janela "re-lê o estado do app", o que não acontece.
- **Altura da `SettingsWindow` 620→612 por medição** (não por estimativa): o harness offscreen ganhou um modo `measure` que cria a janela real (nunca exibida), força cada estado (Current com nota de 2 linhas; Recording com a mensagem de erro de 2 linhas; Confirm) e mede a altura desejada do conteúdo, além do chrome da janela via `GetWindowRect`/`GetClientRect` no handle criado por `WindowInteropHelper` (o harness é DPI-unaware, então WPF DIPs e pixels Win32 virtualizados são a mesma unidade). Resultados: chrome 39 dip; conteúdo 568.67 / 550.68 / 552.71 dip nos três estados, idêntico nos dois temas (mesmas fontes e larguras) → `Height = 39 + 569 (teto arredondado) + 4 (folga) = 612`.
- **Teste de tokens da `MainWindow`**: `MainWindow_OnlyUsesTokensThatExistInBothThemes` em `ThemeServiceTests` (reutiliza o helper e as convenções dos testes de `SettingsWindow`/`FirstRunWindow`); suíte 411→412.
- **Documentação**: `ui.md` §4/§14 (duas rotas de acesso + comportamento de uma instância), `architecture.md` §23 + mapa de arquivos (mesma entrada nas duas rotas), `development.md` (esta seção + continuidade §50).

Fora do escopo (preservado, verificado no diff): OCR, captura, overlay, tray (menu inalterado), hotkeys, instância única, persistência das configurações, dicionários de tema, `FirstRunWindow`, `SettingsWindow.xaml.cs` (nenhum comportamento de controle ou estado alterado), `settings.json` do usuário (SHA-256 idêntico antes/depois), metadados de versão, dependências.

## 60.2 Arquivos

- `src/CapParse/MainWindow.xaml` — linha de título vira um `Grid` (título à esquerda + botão à direita); novo estilo `IconButtonStyle` no escopo da janela.
- `src/CapParse/MainWindow.xaml.cs` — handler `SettingsButton_Click` (chama `App.ShowSettings()`).
- `src/CapParse/App.xaml.cs` — `ShowSettings` `private`→`internal` + comentário corrigido.
- `src/CapParse/SettingsWindow.xaml` — apenas `Height` 620→612.
- `tests/CapParse.Tests/ThemeServiceTests.cs` — novo teste de tokens da `MainWindow`.
- `docs/ui.md`, `docs/architecture.md`, `docs/development.md` — documentação mínima correspondente.
- (fora do repositório) `%TEMP%\CapParseThemeHarness` — modos `measure` e `settings-state` para medição e renders por estado.

## 60.3 Decisões de implementação

- **`internal` e não `public`**: o único consumidor fora da `App` é a `MainWindow` (mesma assembly); `public` ampliaria a superfície da `App` sem necessidade.
- **Estilo derivado do neutro** (e não um template novo): o requisito pedia reutilizar o template existente — `BasedOn` no estilo `Button` herda `ButtonTemplate` com os quatro estados (normal/hover/pressed/foco) e o `IsEnabled` já tratado; apenas geometria, fundo transparente e a fonte de ícone diferem.
- **`FontFamily` com fallback por glifo**: `Segoe Fluent Icons, Segoe MDL2 Assets` — no Windows 10 a primeira fonte não existe e o glifo vem da MDL2; no 11 ambas existem (o glifo U+E713 é o mesmo nas duas). Sem pacote de ícones, sem dependência.
- **Altura fixa única (612)** em vez de `SizeToContent`: os três estados têm alturas diferentes; redimensionar a janela a cada troca de estado seria um salto visual indesejado. 612 acomoda o estado mais alto (Current c/ nota de 2 linhas) com a margem inferior normal (20 dip da grade + ~4 dip de folga) e, em janelas com chrome menor (ex.: Windows 10, ~31 dip), deixa um respiro ainda maior — nunca corta.
- **Comentário, não código**: o comportamento do `ShowSettings` (ativar a janela aberta) já era o correto; apenas a documentação em código estava em desacordo com o comportamento — corrigido o comentário (AGENTS.md §34: desacordo resolvido como "documentação desatualizada").

## 60.4 Evidências de build e testes

- `dotnet build` + `dotnet test` em **Debug** — 0 erros, **412/412 aprovados** (411 anteriores + 1 novo); em **Release** — 0 erros, **412/412 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo.
- `git diff --check` limpo; diff limitado aos arquivos do §60.2.
- Medição e renders: §50.5 (números completos); PNGs de referência em `%TEMP%\capparse-settings-612\` (`settings-{light,dark}-{current,recording,confirm}.png`, `MainWindow-{light,dark}.png`).

## 60.5 Validação visual e conclusão

- **Vision (10/12 imagens da sessão)**: os 6 renders estado×tema da `SettingsWindow` em 612 (sem corte de conteúdo; rodapé a ~24 dip do painel Tema nos dois temas) e os 2 renders da `MainWindow` (glifo da engrenagem presente no canto superior direito, título à esquerda, layout preservado nos dois temas).
- **Validação manual pelo usuário (executável)**: concluída antes do commit — abrir Settings pela engrenagem da `MainWindow` e pelo tray; acionar a engrenagem com a `SettingsWindow` já aberta (a mesma janela é ativada); temas claro e escuro; foco por teclado (Tab/Enter), tooltip e estados interativos (hover/pressed/anel de foco) da engrenagem; `SettingsWindow` nos estados Current/Recording/Confirm com erro; escalas de DPI 100/125/150, quando disponíveis.
- **Commit**: publicado em `9256ec7` (feat: add settings button to the main window) + push para `origin/main`.

---

# 61. Preparação da v0.1.0-beta.3 (sessão atual)

Sessão de preparação da terceira candidata beta, a partir do HEAD publicado
`9256ec7` (working tree limpo ao iniciar). Autorizada explicitamente pelo
usuário (Opção A: bump de versão + pacote + tag; a GitHub Release e o upload
do asset serão feitos manualmente pelo usuário).

## 61.1 Escopo executado

- **Bump de versão**: `<Version>` `0.1.0-beta.2`→`0.1.0-beta.3` em
  `src/CapParse/CapParse.csproj` (fonte única de verdade do nome do pacote,
  lida por `build/publish-win-x64.ps1`; `AssemblyVersion`/`FileVersion`
  numéricas inalteradas, como exige o Windows).
- **Pacote de distribuição**: gerado pelo script oficial
  `build/publish-win-x64.ps1` (Restore → build Release → testes Release →
  publish win-x64 self-contained single-file → remoção dos 3 modelos v5 não
  utilizados pelo preset PP-OCRv6 Small → inspeção → ZIP + SHA-256).
- **Tag `v0.1.0-beta.3`** (anotada) criada neste commit e enviada ao
  `origin` (somente a tag; `main` já estava sincronizada).

## 61.2 Evidências

- Build **Release**: 0 erros; 1 aviso — o preexistente xUnit2020 em
  `OcrCollectionGeneratorTests.cs`; nenhum aviso novo.
- Testes **Release**: **412/412 aprovados** (suíte completa, incluindo os
  smoke tests de OCR com o modelo real).
- Pacote: `build/dist/CapParse-v0.1.0-beta.3-win-x64.zip` —
  **104.732.247 bytes**; SHA-256
  `7123857BF0610E1FDADCA8611E0D664D19BAF3A36DD207F06D7582F9C7B083DE`
  (recalculado independentemente com `certutil`, idêntico ao do script).
- Conteúdo do ZIP (inspecionado e extraído com sucesso em pasta temporária):
  exatamente os 5 arquivos esperados — `CapParse.exe` (191.788.182 bytes,
  single-file self-contained com runtime .NET e nativas embutidas) +
  `models/v5/ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx`,
  `models/v6/PP-OCRv6_det_small.onnx`, `models/v6/PP-OCRv6_rec_small.onnx`,
  `models/v6/ppocrv6_dict.txt`. Sem PDB, sem artefatos de desenvolvimento,
  sem segredos.
- Executável publicado: COFF machine `0x8664` (x86_64 / win-x64);
  `ProductVersion` embutida `0.1.0-beta.3+9256ec790de78be14bc00d6cfbe98a641c910f1c`
  (versão correta no commit auditado); `FileVersion` `0.1.0.0` (numérica,
  por design).
- Artefatos históricos preservados: `CapParse-v0.1.0-beta.1-win-x64.zip` e
  `CapParse-v0.1.0-beta.2-win-x64.zip` em `build/dist` intactos (o script só
  substitui o ZIP com o mesmo nome — inexistente para beta.3).
- Tags preexistentes `v0.1.0-beta.1`/`v0.1.0-beta.2` inalteradas; nenhum
  outro commit foi criado além deste; `main` permanece sincronizada com
  `origin/main`.

## 61.3 Pendência

- Publicação da GitHub Release `v0.1.0-beta.3` + upload do ZIP: **manual,
  pelo usuário** (a tag já está no repositório).

---

# 62. Etapa 4 — Settings, persistência e ativação do Modo Direto (sessão atual, trabalho local)

Sessão da Etapa 4 do plano de evolução do Modo Direto (Etapa 1: layout da `FirstRunWindow`; Etapa 2: `GlobalHotkey` multi-id + `HotkeySlots`; Etapa 3: `DirectActionRunner` + integração no `App` — tudo preservado e estendido neste trabalho). **Sem commit, tag ou push**: o trabalho permanece no working tree para revisão.

## 62.1 Escopo executado

- **Preferências persistentes** (`Configuration/AppSettings.cs`, novo campo por campo, `Version` do arquivo mantida em 1): `DirectModeEnabled` (padrão `false`), três hotkeys diretas independentes (`DirectCopyImageHotkey`/`DirectCopyTextHotkey`/`DirectSaveImageHotkey`, padrão null = não configurada), `DirectSavePolicy` (`Manual`/`Automatic`, padrão `Manual` — novo `Configuration/ImageSavePolicy`) e `DirectSaveFolder` (padrão vazio). Migração compatível: cada campo novo é lido com fallback próprio (arquivo legado → modo desativado, slots não configurados, política manual, pasta vazia) e um campo corrompido degrada só a si mesmo — uma instalação existente nunca entra no Modo Direto após a atualização. `Clone()` suporta a semântica transacional da janela.
- **`Configuration/DirectHotkeyApplier.cs`** (novo, puro, testável sem Win32): `Apply` (modo desativado desregistra tudo preservando as combinações; modo ativado registra apenas os slots configurados; slot já na combinação desejada não é re-registrado; falha de registro reporta as combinações) e `Restore` (força os slots de volta ao estado operacional anterior — o rollback da transação).
- **Política de salvamento** (`UI/CropImageSaver.cs`): novo `TrySaveToFolder` (pasta válida exigida; nome gerado com a convenção existente `CapParse-yyyymmdd-HHmmss.png` tornado único por `UniqueFileName` — sufixos ` (2)`, ` (3)`…; nunca sobrescreve; reusa o `WritePng` existente — uma única implementação de salvamento para as duas políticas). `UI/DirectActionRunner.cs`: a dependência de `CropImageSaver` virou um delegate de salvamento que o `App` compõe no momento da ação (manual → diálogo, com cancelamento silencioso; automático → pasta), de modo que a mudança de política vale para a próxima ação sem reinício.
- **Transação de configurações** (`App.xaml.cs`): novo `ApplySettings(AppSettings)` — valida (conflitos entre os quatro slots via `HotkeyConflictValidator`; política automática exige pasta existente) → snapshot do estado operacional (hotkey de captura ativa + slots diretos registrados) → aplica a hotkey de captura (somente se mudada; cadeia de recuperação intacta) → aplica os slots diretos → **só então** commita (configurações em memória + `TrySave` + tema, quando mudado). Qualquer falha restaura o estado operacional anterior (slots diretos via `Restore` + hotkey de captura) e não persiste nada. Substitui as APIs imediatas `SaveSettings`/`ApplyThemePreference`/`SavedCaptureHotkey` (janela agora usa `SavedSettingsSnapshot()` + `DirectSlotOperationalState(slot)` + `ApplySettings`).
- **Registro em startup** (`App.xaml.cs`): `RegisterDirectHotkeys()` registra, apenas quando o modo está ativado, apenas as combinações configuradas; falhas de registro são listadas em uma única mensagem e as combinações permanecem salvas. Nenhuma hotkey direta é registrada por padrão; o `Dispose` do `GlobalHotkey` em `OnExit` libera todos os ids (sem órfãos).
- **`SettingsWindow`** (XAML + code-behind reescritos no mesmo estilo/tema): semântica transacional — todos os controles editam apenas uma cópia pendente (`AppSettings` clone); **Salvar** commita via `ApplySettings` (aplicado → fecha; falha de arquivo → aviso e fecha; rejeitado → restaura o pendente para o salvo, mostra o motivo e mantém a janela aberta); **Cancelar**/fechar descarta o pendente. Painel **Modo Direto**: toggle, três slots com gravação (mesmo padrão de tecla existente, alvo compartilhado), `Limpar`, notas de slots que não puderam ser registrados; seletor de **política de salvamento** e **pasta** (diálogo de pasta do WPF .NET 8, `OpenFolderDialog`; a pasta só aparece/exige-se com a política automática). O painel de tema passa a ser pendente ("aplicada ao salvar"). Altura da janela por `SizeToContent` + teto do `ScrollViewer` na área de trabalho (padrão da Etapa 1, reutilizando `FirstRunWindow.ContentMaxHeight`) — a altura fixa 612 não comportava o novo painel.
- **Documentação**: `ui.md` §13 (salvamento implícito → explícito, com a nuance da política automática), §14 (janela transacional + painéis), §22 (atalhos pós-seleção implementados como Modo Direto, combinações não predefinidas) e §24 (direções remanescentes); `development.md` §50 (estado, evidências, próximos passos) e esta seção.

## 62.2 Decisões de implementação e compatibilidade

1. **`Version` do `settings.json` permanece 1**: os campos novos são aditivos e o loader já tolera campos ausentes (mesma estratégia de `FirstRunPresented` e `ThemePreference`); bumpar a versão faria arquivos legítimos lerem como corrompidos.
2. **Fallback por campo, não por arquivo**: um `DirectSavePolicy` inválido degrada só a política (para `Manual`); uma hotkey direta inválida lê como slot não configurado — o mesmo princípio do tema, estendido aos novos campos.
3. **O runner não conhece a política**: o delegate de salvamento compõe `TrySave` (diálogo) ou `TrySaveToFolder` (pasta) a partir das configurações vivas no instante da ação — sem reconstruir o runner nem reiniciar, e sem uma segunda implementação de salvamento (ambos os caminhos passam pelo `CropImageSaver`).
4. **Rollback unitário**: a transação restaura captura **e** slots diretos juntos (`DirectHotkeyApplier.Restore` + cadeia de recuperação da captura), porque uma falha em qualquer parte rejeita o conjunto; o arquivo só é gravado quando tudo está ativo.
5. **Sem combinações padrão para os slots diretos**: a Etapa 5 (escolha de modo na primeira execução) decidirá eventuais sugestões; nada é registrado por padrão.
6. **Auditoria da Etapa 3** (item obrigatório): concorrência do OCR (`RunRecognitionAsync` — cancelamento, `CompleteRun`/`FailRun` só pelo run mais recente), liberação do `_captureInFlight` em todos os caminhos (callback da sessão, `CAPPARSE_NO_OVERLAY`, `catch`), tratamento de exceções do runner (feedback de bandeja, nunca crash) e descarte da bandeja (`ShowTrayNotification` com guarda de shutdown) foram inspecionados; **nenhuma correção concreta foi necessária** — a única lacuna era a própria integração desta etapa.
7. `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` preservados; versões/tags/releases intocadas; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.

## 62.3 Evidências

- Baseline (antes das edições da etapa): build Debug 0 erros + **447/447** aprovados.
- `dotnet build` + `dotnet test` **Debug**: 0 erros, **476/476 aprovados** (+29 novos: 9 `DirectHotkeyApplierTests`, 10 de `AppSettings` — migração/defaults/fallback por campo/round-trip/clone/slots, 10 de `CropImageSaver` — `TrySaveToFolder`/`UniqueFileName`); `DirectActionRunnerTests` adaptados ao delegate de salvamento (cancelamento do diálogo segue silencioso).
- `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **476/476 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo.
- Cobertura automática do comportamento transacional: modo desativado não registra slots diretos; ativação registra apenas o configurado; desativação desregistra sem apagar as combinações; falha de registro + `Restore` recupera o estado operacional exato; conflitos entre os quatro slots; rejeição da política automática sem pasta válida (validação no `ApplySettings`); nomes únicos sem sobrescrita (dois saves no mesmo segundo → dois arquivos, o primeiro byte-idêntico).
- **Não validado automaticamente** (exige desktop real): a `SettingsWindow` em execução (gravação das quatro hotkeys, toggle, diálogo de pasta, temas), o registro global real das hotkeys diretas (`RegisterHotKey`), a execução das ações diretas com feedback de bandeja, e o comportamento em monitores/DPI reais. A suíte não simula como validado nenhum desses comportamentos.

## 62.4 Arquivos

- Novos: `src/CapParse/Configuration/ImageSavePolicy.cs`, `src/CapParse/Configuration/DirectHotkeyApplier.cs`, `tests/CapParse.Tests/DirectHotkeyApplierTests.cs`.
- Alterados: `src/CapParse/Configuration/AppSettings.cs`, `src/CapParse/Configuration/HotkeySlots.cs`, `src/CapParse/UI/CropImageSaver.cs`, `src/CapParse/UI/DirectActionRunner.cs`, `src/CapParse/App.xaml.cs`, `src/CapParse/SettingsWindow.xaml`, `src/CapParse/SettingsWindow.xaml.cs`, `tests/CapParse.Tests/AppSettingsTests.cs`, `tests/CapParse.Tests/CropImageSaverTests.cs`, `tests/CapParse.Tests/DirectActionRunnerTests.cs`, `docs/ui.md`, `docs/development.md`.
- Preservados intatos (Etapas 1–3): `src/CapParse/FirstRunWindow.*`, `src/CapParse/Platform/GlobalHotkey.cs`, `src/CapParse/Capture/DirectAction.cs`, `src/CapParse/Configuration/HotkeyConflictValidator.cs`, `src/CapParse/OCR/OcrRunOutcome.cs`, `tests/CapParse.Tests/GlobalHotkeyTests.cs`, `tests/CapParse.Tests/FirstRunWindowTests.cs`, `tests/CapParse.Tests/HotkeyConflictValidatorTests.cs`.

## 62.5 Pendências

- **Revisão do usuário** desta etapa (incluindo a validação manual no desktop listada em §62.3) antes de qualquer commit.
- **Etapa 5** (escolha do modo na primeira execução): não iniciada, por escopo.

---

# 63. Etapa 5 — Escolha do modo na primeira execução (sessão atual, trabalho local)

Sessão da Etapa 5 do plano de evolução do Modo Direto (Etapas 1–4 preservadas e estendidas neste trabalho: layout da `FirstRunWindow`, `GlobalHotkey` multi-id, `DirectActionRunner`, Settings transacional + persistência do Modo Direto). **Sem commit, tag ou push**: o trabalho permanece no working tree para revisão.

## 63.1 Escopo executado

- **Escolha do modo na `FirstRunWindow`** (`FirstRunWindow.xaml` + `.xaml.cs`): a apresentação de primeira execução agora explica os dois modos — **Modo Tradicional** (selecionar a região, ver o resultado e escolher copiar ou salvar; recomendado para quem está começando) e **Modo Direto** (a ação configurada é executada na hora, sem a janela de resultado; os atalhos — copiar imagem, OCR + copiar texto, salvar imagem — são definidos pelo usuário em Configurações) — e oferece três ações: **Modo Tradicional** (botão de destaque, confirmado com Enter), **Modo Direto** e **Agora não** (adiar a decisão e continuar com o Modo Tradicional; a escolha pode ser feita depois nas Settings). O botão "Começar" foi substituído por esses três. O shell da Etapa 1 é preservado: `SizeToContent="Height"` + `ScrollViewer` com teto derivado da área de trabalho (`ContentMaxHeight`), então nenhum texto é cortado em qualquer escala de DPI.
- **`FirstRunModeChoice`** (novo enum no code-behind da janela): `Deferred` (padrão — fecha a janela sem escolher, X/Esc, ou "Agora não"), `Traditional`, `Direct`. A janela expõe a choice e não tem efeito colateral próprio: ela não grava nada, não registra hotkey e não toca nas configurações.
- **Integração no `App`** (`App.xaml.cs`): `ShowFirstRunPresentationIfDue` (inalterado no seu gatilho — `FirstRunPresented`, marcado quando a apresentação é *mostrada*, logo a janela nunca reaparece independentemente de como é fechada) agora assina `Closed` da janela. No fechamento, `OnFirstRunModeChosen` aplica a escolha **pelo mecanismo existente de configurações**: `Traditional`/`Deferred` não fazem nada (o flag já está `false` numa instalação nova — nada é gravado, nada é registrado); `Direct` inverte `DirectModeEnabled` através da transação `ApplySettings` (clone pendente com apenas o flag alterado) — como a apresentação nunca cria hotkey, a transação não registra nada e só persiste o flag — e então uma notificação de bandeja aponta o usuário para as Configurações para definir os atalhos. Guard de shutdown: uma escolha feita durante o encerramento é descartada.
- **Documentação**: `ui.md` §23 (apresentação de primeira execução com a escolha do modo) e esta seção + §50.

## 63.2 Decisões de implementação e compatibilidade

1. **Sem novo mecanismo de persistência**: a detecção da primeira execução reusa `FirstRunPresented` e a escolha reusa `DirectModeEnabled` — os dois campos já existiam e já são persistidos no `settings.json` (`Version` permanece 1; nenhuma migração, nem destrutiva nem aditiva, foi necessária).
2. **A escolha é aplicada pela transação existente** (`ApplySettings`), não por uma segunda implementação de ativação: o caminho `Direct` percorre a mesma validação/snapshot/rollback da Settings, e com nenhum slot configurado o applier de hotkeys diretas não emite nenhuma chamada de registro.
3. **A apresentação nunca inventa combinação**: escolher o Modo Direto não preenche as três hotkeys (elas continuam vazias e sem registro global); a janela e a notificação explicam que os atalhos são configurados nas Settings.
4. **Fechar sem escolher é inofensivo**: `Choice` nasce `Deferred`; X/Esc/fechar não gravam nada, não alteram o modo e não impedem o uso normal do aplicativo.
5. **Instalações existentes não veem o assistente repetidamente**: `FirstRunPresented` é `true` em qualquer instalação que já tenha visto a apresentação (marcado no momento em que ela é *mostrada*), e um arquivo legado/ausente é a única condição que a exibe.
6. `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` preservados; pipeline de captura/OCR, política de salvamento, `SettingsWindow` e `GlobalHotkey` intocados nesta etapa; versões/tags/releases intocadas; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.
7. Os achados M1–M5/I1–I3 da auditoria integrada das Etapas 1–4 permanecem abertos (fora do escopo desta etapa, por regra).

## 63.3 Evidências

- Baseline (auditoria integrada das Etapas 1–4): 476/476 aprovados em Debug e Release.
- `dotnet build` + `dotnet test` **Debug**: 0 erros, **483/483 aprovados** (+7 novos: 5 de `FirstRunWindow` — choice padrão `Deferred` ao fechar sem escolher, os três botões setam a choice e fecham a janela, a apresentação explica os dois modos com a nota dos atalhos; 2 de `AppSettings` — a escolha do Modo Direto persiste o flag sem criar nenhuma hotkey (slots permanecem nulos, política manual), e a escolha/adiamento do Modo Tradicional mantém o modo desativado entre inicializações com `FirstRunPresented` persistido).
- `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **483/483 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo.
- O smoke test real de OCR (engine + modelos locais) segue aprovado dentro da suíte.
- **Não validado automaticamente** (exige desktop real): a apresentação em execução (clique nos três botões, Enter no modo recomendado, X/Esc), o modo direto ativado na primeira execução com a configuração subsequente dos atalhos nas Settings e a notificação de bandeja, o registro global real das hotkeys diretas, e o comportamento em monitores/DPI reais (a validação visual da `FirstRunWindow` em diferentes escalas — pendente da Etapa 1 — continua devida, agora com o conteúdo ampliado).

## 63.4 Arquivos

- Alterados: `src/CapParse/FirstRunWindow.xaml`, `src/CapParse/FirstRunWindow.xaml.cs`, `src/CapParse/App.xaml.cs`, `tests/CapParse.Tests/FirstRunWindowTests.cs`, `tests/CapParse.Tests/AppSettingsTests.cs`, `docs/ui.md`, `docs/development.md`.
- Nenhum arquivo novo nesta etapa (o enum `FirstRunModeChoice` vive no code-behind da janela); nenhum outro arquivo foi tocado.

## 63.5 Pendências

- **Revisão do usuário** desta etapa (incluindo a validação manual no desktop listada em §63.3) antes de qualquer commit.

---

# 64. Hotfix — `SettingsWindow` crash no `ControlTemplate` do toggle (sessão local)

Correção de um crash real reportado: ao abrir a Configurações, o processo morria com `O TargetType de ControlTemplate 'Button' não corresponde ao tipo de modelo 'ToggleButton'`.

## 64.1 Causa raiz

Em `SettingsWindow.xaml`, o `Style x:Key="ToggleSwitchStyle"` (TargetType `ToggleButton`) referenciava `Template = {StaticResource ButtonTemplate}` — um `ControlTemplate` com `TargetType="Button"`, aplicado ao `ToggleButton x:Name="DirectModeToggle"`. O WPF valida o `TargetType` do template contra o tipo do controle no **primeiro layout pass** (quando a janela é exibida); compilação XAML e testes que nunca exibem a janela não capturam a falha — o crash só apareceu no desktop.

## 64.2 Correção

- `SettingsWindow.xaml`: novo `ControlTemplate x:Key="ToggleButtonTemplate"` com `TargetType="ToggleButton"` (mesmo visual do toggle); `ToggleSwitchStyle` agora usa esse template. `ButtonTemplate` e os estilos de `Button` intactos; `DirectModeToggle` e o UI de Modo Direto preservados.
- `SettingsWindow.xaml.cs` (testabilidade, sem mudança de comportamento em produção): `App` passou de cast duro `(App)Application.Current` para `Application.Current as App` (nulo apenas no host de teste); construtor, `ShowState` e `ShowSlot` usam fallback `AppSettings.Load()`/null-conditional (a mesma fonte que o `App` carrega); `SaveButton_Click` usa `App!` (só é alcançável com o app em execução).
- **Teste de regressão** (`tests/CapParse.Tests/SettingsWindowTemplateTests.cs`, novo): constrói a janela real em thread STA e força a instanciação dos templates (Measure/Arrange em `DirectModeToggle` + `ChangeButton`/`SaveButton`/`CancelButton`) — o passo exato que lançava. Verificado red/green: com o style apontando para `ButtonTemplate` o teste **falha** com a exceção exata; com a correção, **passa**.

## 64.3 Defeitos de infraestrutura de teste encontrados e corrigidos

1. `RunOnStaThread` (em `FirstRunWindowTests`) **engolia exceções** do action (o dispatcher as descartava): qualquer teste STA era incapaz de falhar — verificado com probe. Corrigido para capturar e re-lançar na thread do teste.
2. Conflito do `Application` único por processo entre `ThemeServiceTests` (criava um `Application` estático) e os testes da `SettingsWindow`: resolvido com `TestApplication.Ensure()` (novo, `tests/CapParse.Tests/TestApplication.cs` — lock + adotar-ou-criar) e serialização das classes na collection `WpfApp` (as dictionaries de tema do `Application` compartilhado não são thread-safe).

## 64.4 Evidências

- `dotnet build` + `dotnet test` Debug: 0 erros, **484/484 aprovados** (4 execuções consecutivas — estável).
- `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **484/484 aprovados**.
- Único aviso: o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`.
- **Não validado automaticamente** (exige desktop real): abrir a janela de Configurações em execução.

## 64.5 Pendências

- Revisão do usuário (incluindo a validação manual da janela) antes de qualquer commit.

---

# 65. Etapa corretiva — hotkey tradicional no Modo Direto + estado dos atalhos (sessão atual, trabalho local)

Corrige três problemas confirmados pelo usuário: (1) com o Modo Direto ativo, o hotkey tradicional continuava registrado e iniciava a captura tradicional; (2) a combinação tradicional salva bloqueava os slots diretos (impossibilitando, p. ex., atribuir `Ctrl + Shift + X` a um slot); (3) a UI mantinha um aviso de falha de registro mesmo depois que a combinação passa a funcionar. **Sem commit, tag ou push.**

## 65.1 Causas raiz

1. **Ciclo de vida** (`App.xaml.cs`): `OnStartup` chamava `RegisterCaptureHotkey()` incondicionalmente (o startup em Modo Direto registrava o atalho tradicional), e `ApplySettings` nunca desregistrava o hotkey tradicional ao ativar o Modo Direto (a transação só tocava os slots diretos).
2. **Validação** (`ApplySettings`): o mapa de conflitos incluía sempre `[Capture] = pending.CaptureHotkey`, mesmo com o Modo Direto ativo (quando o hotkey tradicional não está registrado).
3. **Feedback** (`SettingsWindow.ShowSlot`): o aviso por slot era calculado a partir do **estado pendente** da janela (`_pending.DirectModeEnabled` + combinação pendente) comparado com o registro atual — um ajuste ainda não salvo já produzia um falso "não pôde ser registrado", e o aviso só sumia se a condição pendente mudasse, não quando o registro real era corrigido.

## 65.2 Correção

- **`Configuration/HotkeyTransaction.cs`** (novo): as decisões puras do lado de hotkeys da transação — `RegisterCaptureAtStartup` (o startup em Modo Direto não registra a captura tradicional), `PlanCapture` (Modo Direto → desregistrar o hotkey tradicional, preservando a combinação salva; Modo Tradicional → registrar quando a combinação mudou ou quando o modo volta do Direto, senão manter) e `FindConflicts` (consciente do modo: no Direto a combinação tradicional salva não bloqueia slot direto; os slots diretos sempre se checam entre si; no Tradicional a validação anterior se mantém).
- **`App.xaml.cs`**: `OnStartup` ramifica no modo (Direto → cria o `GlobalHotkey` e registra apenas os slots diretos; Tradicional → `RegisterCaptureHotkey` + `RegisterDirectHotkeys`, que no Direto retorna cedo); `ApplySettings` usa `HotkeyTransaction.FindConflicts` e `PlanCapture` — a desregistração do hotkey tradicional faz parte da transação (snapshot + rollback: no rollback de uma transação em Modo Direto o estado anterior não tem hotkey tradicional, então a cadeia de `HotkeyRecovery` nunca o re-registra com o modo ativo).
- **`Configuration/DirectModeStatus.cs`** (novo): o modelo de estado pequeno da UI — `SlotWarningVisible` (aviso só com modo ativo + combinação salva + slot sem registro no OS: o aviso reflete o estado **efetivo**, nunca o pendente, e é limpo assim que o registro vira bem-sucedido) e `Message` (status dinâmico: nenhum slot configurado → orienta configurar; alguns → nomeia as ações sem atalho, sem tratar como erro; três configurados e registrados → "configuração completa"; três configurados com falha de registro → aponta para os avisos por slot).
- **`SettingsWindow.xaml` / `.xaml.cs`**: nova `DirectModeStateText` no painel do Modo Direto (oculta com o modo desligado, desabilitada junto do painel); `ShowState` atualiza a mensagem via `DirectModeStatus.Message` (configuração pendente + registros vivos); `ShowSlot` calcula o aviso via `DirectModeStatus.SlotWarningVisible` a partir do snapshot **commitado** + `DirectSlotOperationalState` (estado real do OS); `SlotLabel` reusa `DirectModeStatus.SlotName` (fonte única dos nomes).
- **Testes** (novos): `HotkeyTransactionTests` (10 testes: startup em ambos os modos, transições entre modos — incluindo "Modo Direto → desregistrar sem apagar a preferência" e "voltar ao Tradicional re-registra a combinação salva" — a combinação `Ctrl + Shift + X` livre para slot direto no Direto, conflitos entre slots diretos mantidos, rollback completo de uma transação com falha de registro) e `DirectModeStatusTests` (9 testes: o aviso por slot nas quatro combinações de estado, a mensagem dinâmica em zero/um/dois/três slots configurados + estado de registro) e `SettingsWindowCancelTests` (1 teste WPF: cancelar a janela descarta as alterações pendentes e o arquivo de configurações não é tocado).

## 65.3 Evidências

- `dotnet build` + `dotnet test` **Debug**: 0 erros, **507/507 aprovados** (3 execuções consecutivas — estável; +23 testes novos).
- `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **507/507 aprovados**; sem avisos novos (apenas o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`).
- **Não validado automaticamente** (exige desktop real): o registro/desregistro global real de `Ctrl + Shift + X` entre os modos (transições nas Settings e o startup já configurado para o Modo Direto), a atribuição de `Ctrl + Shift + X` a um slot direto com o Modo Direto ativo, o sumir do aviso de falha após a combinação passar a funcionar, e as mensagens de status em execução.

## 65.4 Arquivos

- Novos: `src/CapParse/Configuration/HotkeyTransaction.cs`, `src/CapParse/Configuration/DirectModeStatus.cs`, `tests/CapParse.Tests/HotkeyTransactionTests.cs`, `tests/CapParse.Tests/DirectModeStatusTests.cs`, `tests/CapParse.Tests/SettingsWindowCancelTests.cs`.
- Alterados: `src/CapParse/App.xaml.cs`, `src/CapParse/SettingsWindow.xaml`, `src/CapParse/SettingsWindow.xaml.cs`, `docs/ui.md`, `docs/development.md`.
- Nenhum outro arquivo foi tocado; `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` preservados; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.

## 65.5 Pendências

- **Revisão do usuário** desta etapa (incluindo a validação manual em execução listada em §65.3) antes de qualquer commit.
- Nenhum passo seguinte está iniciado: o trabalho acumulado (Etapas 1–5, hotfix §64 e esta etapa corretiva) aguarda revisão.


---

# 66. Etapa corretiva — isolamento absoluto entre Modo Tradicional e Modo Direto (sessão atual, trabalho local)

Corrige o defeito reportado pelo usuário: com o Modo Direto ativo (ou pendente na janela de Configurações), clicar em **Alterar** para mapear uma das três ações diretas e pressionar `Ctrl + Shift + X` iniciava a **captura tradicional** em vez de registrar a combinação no slot selecionado. **Sem commit, tag ou push.**

## 66.1 Causa raiz (evidências da auditoria)

1. **A alteração de modo é pendente, mas o registro no OS só reage no "Salvar"** (`App.xaml.cs` + `SettingsWindow.xaml.cs`): o toggle "Ativar Modo Direto" da janela só modifica o clone `_pending`; a desregistração do hotkey tradicional (id=1, callback `() => StartCapture()`) acontecia apenas em `ApplySettings` (botão Salvar) ou no startup. Assim, com o modo ligado (na percepção do usuário) e a janela aberta, o hotkey global `Ctrl + Shift + X` **continuava registrado no OS**: ao pressioná-lo durante o mapeamento, o Windows despachava `WM_HOTKEY` para a janela oculta → `GlobalHotkey.OnWindowMessage` encontrava o id=1 em `_entries` → `StartCapture()` → o overlay tradicional abria em paralelo ao alvo de gravação. O §65 havia corrigido o ciclo de vida do modo **commitado** (startup + Salvar), mas não a **janela de modo pendente** (a sessão da janela de Configurações) — exatamente o caminho do defeito.
2. **O callback da captura tradicional não validava o modo**: `() => StartCapture()` disparava incondicionalmente. Qualquer caminho que deixasse o registro vivo (modo pendente, `WM_HOTKEY` enfileirado antes da desregistração, registro residual) iniciava uma captura tradicional.
3. **Mensagens `WM_HOTKEY` enfileiradas**: são entregues quando o dispatcher faz o pump; a entrega consulta `_entries` no momento da entrega (após `Unregister`, o id não tem entrada → mensagem descartada). A propriedade já existia no código, mas **nenhum teste a fixava** — e era a única proteção do caminho de fila de mensagens.
4. Demais peças auditadas e confirmadas corretas: `PlanCapture`/`RegisterCaptureAtStartup`/`DirectHotkeyApplier`/rollback (não há caminho que re-registre a captura tradicional com o modo commitado no Direto), uma única instância de `GlobalHotkey`/janela oculta, sem `InputBinding`/`KeyBinding` WPF de captura, e a `FirstRunWindow` aplicando o modo pela mesma transação.

## 66.2 Correção

- **`Configuration/CaptureHotkeyCoordinator.cs`** (novo): dono operacional do registro da captura tradicional — `Active` (combinação registrada, ou null) + as operações conscientes do modo **efetivamente em vigor** (commitado + pendente da janela aberta): `Start` (startup por modo), `ApplyPendingMode` (toggle da janela: pendente Direto suspende — desregistrar não falha, e libera até um registro que o estado-sombra não conhecia; pendente Tradicional re-registra só se o commitado for Tradicional), `SyncWithCommittedMode` (janela fechada sem salvar: o registro volta ao estado que o modo commitado prescreve), `ApplyPlan` (metade de captura da transação de Salvar, via `HotkeyTransaction.PlanCapture` + cadeia de `HotkeyRecovery`), `Restore` (metade de rollback: anterior nulo → suspende; a cadeia de recuperação **nunca** re-registra a captura com o modo Direto em vigor). Toda a interação com o OS entra por delegates injetados (testável sem Windows).
- **`Configuration/HotkeyTransaction.cs`**: nova decisão pura `TraditionalCaptureAllowed(committedDirectMode, pendingDirectMode)` — o guard do callback: só dispara quando o modo Tradicional está efetivamente em vigor.
- **`App.xaml.cs`**: o campo `_activeHotkey` foi substituído pelo `CaptureHotkeyCoordinator` (fonte única; `ActiveHotkey` agora lê `coordinator.Active`); o startup cria **uma** `GlobalHotkey` nos dois ramos de modo e o coordenador; o callback da captura tradicional passou a ser `OnTraditionalCaptureHotkey()` (guard do modo antes de `StartCapture()`); `ApplySettings` usa `ApplyPlan`/`Restore` do coordenador (snapshot/rollback preservados); novos métodos `internal` `SettingsWindowPendingDirectModeChanged`/`SettingsWindowClosed` (o `Closed` da janela de Configurações chama o segundo); `ApplyCaptureHotkey`/`RestoreCaptureHotkey` removidos — a lógica vive no coordenador.
- **`SettingsWindow.xaml.cs`**: `DirectModeToggle_Toggled` notifica o aplicativo (`App?.SettingsWindowPendingDirectModeChanged`) — a suspensão/restauração do registro acompanha o toggle **imediatamente**, não no Salvar; no host de teste (`App` nulo) a notificação é no-op.
- **`Platform/GlobalHotkey.cs`**: seam de teste `internal IntPtr WindowHandle` (usado apenas pelos testes via `InternalsVisibleTo`) para postar uma `WM_HOTKEY` real na janela oculta exata.
- **Testes**: ver §66.3.

## 66.3 Testes de regressão (os 9 cenários obrigatórios)

| # | Cenário | Cobertura |
|---|---------|-----------|
| 1 | Modo Direto ativo nunca chama `StartCapture` via callback tradicional | `HotkeyTransactionTests.TraditionalCaptureAllowed_*` (guard puro, 4 combinações) + `GlobalHotkeyStaleMessageTests` (mensagem real neutralizada) + `CaptureHotkeyCoordinatorTests` (nenhum registro vivo no Direto) |
| 2 | Mensagem de captura previamente enfileirada não inicia captura após a transição | `GlobalHotkeyStaleMessageTests.StaleHotkeyMessage_AfterUnregister_DoesNotTriggerTheAction` — `WM_HOTKEY` **real** postado na janela oculta real, pump do message loop real, hook real; controle positivo (`HotkeyMessage_ForARegisteredId_StillTriggersTheAction`) |
| 3 | `Ctrl + Shift + X` é aceito pelo mapeador no Direto sem disparar captura/ação global | `CaptureHotkeyCoordinatorTests.PendingDirectMode_SuspendsTheTraditionalCapture_ForTheMapping` + guard (#1); a aceitação pela tecla no controle WPF é a parte manual |
| 4 | Salvar Modo Direto deixa registrados somente os slots diretos configurados | `CaptureHotkeyCoordinatorTests.SavingDirectMode_LeavesOnlyTheConfiguredDirectSlotsRegistered` (transação completa com fakes: captura desregistrada, só o slot configurado vivo) |
| 5 | Voltar ao Tradicional desregistra os slots diretos e restaura a captura | `CaptureHotkeyCoordinatorTests.SavingTraditionalMode_UnregistersTheDirectSlots_RestoresTheCapture` |
| 6 | Cancelar o mapeamento não modifica registros nem preferências | `CaptureHotkeyCoordinatorTests.CancelingTheWindow_RestoresTheRegistration_TheCommittedModePrescribes` + `ClosingTheWindow_WithoutAnyPendingChange_IsANoOp` + `SettingsWindowCancelTests` (janela real, arquivo intocado) |
| 7 | Startup em Modo Direto nunca registra a captura tradicional | `CaptureHotkeyCoordinatorTests.Startup_DirectMode_NeverRegistersTheTraditionalCapture` + `HotkeyTransactionTests.Startup_DirectMode_*` (preexistente) |
| 8 | Falha de registro não deixa a recuperação reativar a captura no Direto | `CaptureHotkeyCoordinatorTests.FailedTransactionInDirectMode_TheRecoveryChainCannotReactivateTheCapture` (+ `PendingTraditionalMode_WhileCommittedDirect_NeverRegistersTheCapture`) |
| 9 | Combinações duplicadas entre slots diretos continuam rejeitadas | `HotkeyTransactionTests`/`HotkeyConflictValidatorTests` (preexistentes, intactos) |

Infraestrutura: as duas classes que usam `RegisterHotKey` real (`GlobalHotkeyMultiIdTests`, `GlobalHotkeyStaleMessageTests`) passaram a compartilhar a collection `Win32Hotkeys` (serialização — `RegisterHotKey` é processual), e o novo teste usa combinações disjuntas (`Ctrl + Alt + F18/F19`).

## 66.4 Evidências

- `dotnet build` + `dotnet test` **Debug**: 0 erros, **527/527 aprovados** (3 execuções consecutivas — estável; +20 testes novos: 12 do coordenador, 2 da mensagem `WM_HOTKEY` real, 4 do guard, 2 de coleção/combinações).
- `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **527/527 aprovados**; sem avisos novos (apenas o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`).
- **Não validado automaticamente** (exige desktop real): a reprodução exata do defeito (ligar o Modo Direto → Configurações → *Alterar* num slot → pressionar `Ctrl + Shift + X` → a combinação é gravada no slot e nenhum overlay abre), o `WM_HOTKEY` gerado pelo próprio OS a partir de uma tecla real, as transições de modo em execução e o startup já configurado para o Modo Direto.

## 66.5 Arquivos

- Novos: `src/CapParse/Configuration/CaptureHotkeyCoordinator.cs`, `tests/CapParse.Tests/CaptureHotkeyCoordinatorTests.cs`, `tests/CapParse.Tests/GlobalHotkeyStaleMessageTests.cs`.
- Alterados: `src/CapParse/App.xaml.cs`, `src/CapParse/SettingsWindow.xaml.cs`, `src/CapParse/Platform/GlobalHotkey.cs` (seam `WindowHandle`), `src/CapParse/Configuration/HotkeyTransaction.cs` (`TraditionalCaptureAllowed`), `tests/CapParse.Tests/HotkeyTransactionTests.cs`, `tests/CapParse.Tests/GlobalHotkeyTests.cs` (collection `Win32Hotkeys`), `docs/development.md`.
- Não alterados: pipeline de captura/OCR, política de salvamento, `DirectHotkeyApplier`, `HotkeyRecovery`, `DirectModeStatus`, `HotkeyConflictValidator`, `FirstRunWindow`, design visual; `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` preservados; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.

## 66.6 Pendências

- **Revisão do usuário** desta etapa (incluindo a validação manual no desktop listada em §66.4) antes de qualquer commit.
- O trabalho acumulado (Etapas 1–5, hotfix §64, etapa corretiva §65 e esta §66) permanece no working tree aguardando revisão.

---

# 67. Etapa corretiva — conflitos de hotkey entre modos mutuamente exclusivos (sessão atual, trabalho local)

Corrige o defeito reportado pelo usuário: com a hotkey tradicional de captura e um slot direto configurados com a **mesma** combinação (p. ex., `Ctrl + Shift + X` nas duas), ao **desativar** o Modo Direto e clicar em **Salvar** a janela rejeitava a mudança: “Dois atalhos usam a mesma combinação: Ctrl + Shift + X. Escolha combinações diferentes para aplicar as alterações.” Os modos são mutuamente exclusivos e nunca ativos ao mesmo tempo, portanto não existe conflito lógico entre as famílias de hotkey. **Sem commit, tag ou push.**

## 67.1 Causa raiz (evidências da auditoria)

- **Caminho real do Salvar**: `SettingsWindow.SaveButton_Click` → `App.ApplySettings(_pending)` (`App.xaml.cs:864`) → `HotkeyTransaction.FindConflicts(pending)`; a janela **não** valida conflitos por conta própria. `conflicts.Count > 0` → `Rejected` com a mensagem exata observada pelo usuário.
- **`HotkeyTransaction.FindConflicts`** (`src/CapParse/Configuration/HotkeyTransaction.cs`): o mapa de slots incluía **sempre** os três slots diretos e adicionava o slot de captura quando `!DirectModeEnabled`. No cenário reproduzido (`pending.DirectModeEnabled == false`, captura = `Ctrl + Shift + X`, slot “salvar imagem” = `Ctrl + Shift + X`), o mapa continha a combinação nos dois slots → `HotkeyConflictValidator.FindConflicts` (função pura: reporta combinações com contagem > 1 no mapa dado) reportou o conflito → rejeição.
- O hotfix §65 corrigiu apenas o lado do Modo Direto (excluir a captura do mapa no Direto) e deixou o lado do Modo Tradicional comparando o hotkey de captura **registrado** com os slots diretos **desregistrados** — o espelho do mesmo bug. O teste `TraditionalMode_TheCaptureCombination_StillBlocksADirectSlot` fixava o comportamento incorreto.

## 67.2 Correção

- **`HotkeyTransaction.FindConflicts`** (função pura de validação — o menor reparo possível, sem tocar na transação, no rollback nem na UI): o mapa de slots passou a ser **exclusivo por modo de destino** — no Modo Direto entram apenas os três slots diretos (que continuam se validando entre si; a hotkey tradicional desregistrada não participa); no Modo Tradicional entra apenas o slot de captura (os slots diretos desregistrados não participam). Uma combinação salva nas duas famílias é válida nas duas; alternar modo nunca exige mudar atalho. `HotkeyConflictValidator` (contrato: duplicatas dentro do mapa fornecido) e o restante do fluxo transacional (`PlanCapture`, `CaptureHotkeyCoordinator`, `DirectHotkeyApplier`, snapshots/rollback, cancelamento) ficaram intactos.
- **`App.xaml.cs`**: apenas o comentário do passo 1 de `ApplySettings` atualizado para descrever a regra por modo de destino (sem mudança de código).

## 67.3 Regra final de validação de conflitos

| Modo de destino (`pending.DirectModeEnabled`) | Slots validados | Consequência |
|---|---|---|
| `false` (Tradicional) | apenas `Capture` | slots diretos desregistrados não conflitam com a captura; combinação compartilhada entre as famílias é válida |
| `true` (Direto) | os 3 slots diretos, entre si | a captura desregistrada não bloqueia slot direto; dois slots diretos iguais **continuam rejeitados** |

Falhas reais de `RegisterHotKey` (combinação possuída por outro aplicativo) continuam sendo tratadas como falha operacional no passo de registro (mensagem “não pôde ser registrada” + rollback), e nunca como duplicação lógica entre modos. Cancelar a janela continua sem aplicar nem persistir nada (coberto pelos testes preexistentes de §66).

## 67.4 Testes de regressão

Novos em `HotkeyTransactionTests` (6): `TraditionalMode_EveryDirectSlotMayShareTheCaptureCombination`; `TraditionalToDirect_SwitchWithSharedCombination_IsAllowed`; `DirectToTraditional_SwitchWithSharedCombination_IsAllowed`; `DirectToTraditional_SwitchWithSharedCombination_LeavesOnlyTheCaptureActive` (transação completa com fakes: só a captura permanece registrada); `TraditionalToDirect_SwitchWithSharedCombination_LeavesOnlyTheDirectSlotsActive` (transação completa com fakes: só o slot direto permanece registrado); `SharedCombination_WhoseRegistrationFails_IsAnOperationalFailure_NotAConflict` (falha de registro ≠ conflito lógico, rollback restaura o estado anterior). Alterado (1): `TraditionalMode_TheCaptureCombination_StillBlocksADirectSlot` → `..._DoesNotBlockADirectSlot` (regra nova: sem conflito no Tradicional). Preexistentes que cobrem o restante da lista obrigatória: `DirectMode_TheSavedCaptureCombination_DoesNotBlockADirectSlot` (Direto), `DirectMode_TheSameCombinationOnTwoDirectSlots_StillConflicts` (slots diretos iguais), `SettingsWindowCancelTests` + `CaptureHotkeyCoordinatorTests.CancelingTheWindow_*` (cancelamento). Testes de decisão pura (sem Windows) — os cenários de mensagem `WM_HOTKEY` real do §66 não foram tocados.

## 67.5 Evidências

- `dotnet build CapParse.sln -c Debug`: 0 erros; 1 aviso (o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`).
- `dotnet test CapParse.sln -c Debug`: 0 falhas, **533/533 aprovados** (527 anteriores + 6 novos; 1 alterado).
- `dotnet build CapParse.sln -c Release`: 0 erros; 1 aviso (o mesmo preexistente).
- `dotnet test CapParse.sln -c Release`: 0 falhas, **533/533 aprovados**.
- `HotkeyTransactionTests` isoladamente: 22/22; os 8 testes diretos do cenário compartilhado (novos + alterado + o preexistente de Direto): 8/8.
- **Não validado automaticamente** (exige desktop real): o cenário manual §11 do prompt (alternar os modos com a mesma combinação salva nos dois).

## 67.6 Arquivos

- Alterados: `src/CapParse/Configuration/HotkeyTransaction.cs` (`FindConflicts`), `src/CapParse/App.xaml.cs` (comentário do passo 1 de `ApplySettings`), `tests/CapParse.Tests/HotkeyTransactionTests.cs`, `docs/development.md`.
- Novos: nenhum.
- Não alterados: `HotkeyConflictValidator`, `CaptureHotkeyCoordinator`, `DirectHotkeyApplier`, `GlobalHotkey`, `SettingsWindow` (layout e código), pipeline de captura/OCR, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY`; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.

## 67.7 Pendências

- **Validação manual** do cenário §11 do prompt no desktop (mesma combinação nos dois modos, alternar nos dois sentidos).
- **Revisão do usuário** antes de qualquer commit; o trabalho acumulado (Etapas 1–5, hotfixes §64, §65, §66 e esta §67) permanece no working tree.

---

# 68. Etapa corretiva — falha residual de registro do hotkey tradicional na transição Direto → Tradicional (sessão atual, trabalho local)

Corrige o defeito reportado pelo usuário: na janela Configurações, ao alternar de volta ao Modo Tradicional com a **mesma** combinação salva nos dois modos (p. ex., `Ctrl + Shift + X` na captura e num slot direto), a aplicação rejeitava o Salvar com “O novo atalho de captura não pôde ser registrado. Outro aplicativo pode já estar usando essa combinação.” — falha falsa: o “outro aplicativo” era o próprio slot direto do processo, ainda registrado no instante em que o hotkey tradicional tentou ser registrado. **Sem commit, tag ou push.**

## 68.1 Causa raiz (evidências da auditoria)

- **Ordem transacional em `App.ApplySettings`**: o passo 3 aplicava o lado da captura (`CaptureHotkeyCoordinator.ApplyPlan` → `HotkeyTransaction.PlanCapture` → `RegisterCapture` → `HotkeyRecovery.Resolve` → `RegisterHotKey` real, id=1) **antes** do passo 4 (`DirectHotkeyApplier.Apply`) desregistrar os slots diretos do modo que saía. Na transição Direto → Tradicional com combinação compartilhada, `RegisterHotKey(id=1, Ctrl+Shift+X)` falhava com `ERROR_HOTKEY_ALREADY_REGISTERED` porque o id 2/3/4 **do próprio processo** ainda detinha a combinação — `GlobalHotkey.Register` documenta exatamente esse caso (“by another id of this process or by another application”).
- **Cadeia de recuperação**: com `previous = null` (a captura estava suspensa no Direto) e o padrão = a própria combinação compartilhada, `HotkeyRecovery.Resolve` esgotava os três níveis e retornava `null` → `captureOk = false` → rollback → a mensagem genérica “Outro aplicativo pode já estar usando essa combinação” (o `else` da mensagem de falha de `ApplySettings`).
- **Por que só agora**: o hotfix §67 permitiu a mesma combinação nas duas famílias (antes, a validação rejeitava a combinação compartilhada antes da transação, então a colisão intra-processo nunca ocorria). A permissão lógica foi corrigida, mas a **ordem** (registrar a captura antes de liberar o slot do regime anterior) nunca foi ajustada.
- **Demais caminhos auditados e corretos**: com o Modo Direto ativo ou pendente, `PlanCapture` emite apenas `Unregister` (nenhuma tentativa de registro da preferência adormecida); a UI lê estado vivo (`ActiveHotkey`/`DirectSlotOperationalState`), então não há aviso obsoleto — a mensagem box era o resultado real (e falso) da última transação.

## 68.2 Correção

- **`Configuration/DirectHotkeyApplier.cs`**: novo método puro `Release(desired, before, unregister)` — a fase de liberação: desregistra, **antes de qualquer registro novo**, todo slot que o estado de destino não quer (modo desativado, ou slot limpo). Desregistrar não falha; o rollback (`Restore`) continua restaurando o estado inteiro.
- **`App.xaml.cs`** (`ApplySettings`): nova ordem transacional — (2) snapshot → (3) `DirectHotkeyApplier.Release` (libera os slots diretos que o destino não quer) → (4) lado da captura (`ApplyPlan`) → (5) lado direto (`Apply`; os slots já liberados são no-op) → (6) commit/rollback. Assim, na transição Direto → Tradicional a combinação compartilhada está livre quando o id=1 registra, e na transição Tradicional → Direto a captura já está suspensa quando os slots diretos registram. Snapshots, `Restore` (direto e captura), validação de conflitos, cancelamento e as regras do §67 estão intactos.

## 68.3 Regra final de ordenação

| Transição | Ordem efetiva | Colisão intra-processo |
|---|---|---|
| Direto → Tradicional | liberar slots diretos → registrar captura → (re)aplicar slots (no-op) | a combinação do slot liberado está livre antes do `RegisterHotKey` do id=1 |
| Tradicional → Direto | liberar (no-op) → suspender captura → registrar slots diretos | a captura cede a combinação antes do `RegisterHotKey` dos ids 2–4 |
| Mesmo modo | liberar o que o destino limpa → aplicar | sem mudança de família, sem colisão |

Falhas reais de `RegisterHotKey` (combinação de outro aplicativo) continuam reportadas como falha operacional, com rollback intacto; a preferência tradicional pode ser editada e salva no Modo Direto sem ocupar combinação global alguma.

## 68.4 Testes de regressão (9 novos)

- `DirectHotkeyApplierTests` (3, puros/fakes): `Release_ModeDisabled_UnregistersEveryRegisteredSlot`, `Release_ModeEnabled_UnregistersOnlyTheClearedSlots`, `Release_NothingToRelease_MakesNoCalls`.
- `CaptureHotkeyCoordinatorTests` (6, transacionais com o novo fake `SharedCombinationRegistry` — modela o espaço de combinações **intra-processo**: uma combinação só pode ser detida por um registro vivo de cada vez, qualquer id, + donos externos): `DirectToTraditional_SharedCombination_ReleasedFirst_TheCaptureRegisters` (ordem corrigida commita, só a captura fica ativa), `DirectToTraditional_SharedCombination_RegisteringBeforeReleasing_Fails` (controle que reproduz deterministicamente a falha antiga, evidência da causa raiz), `TraditionalToDirect_SharedCombination_TheCaptureIsSuspendedBeforeTheDirectSlotRegisters`, `DirectModeActive_ChangingTheTraditionalPreference_NeverAttemptsARegistration` (só o suspend no-op, zero tentativas de registro), `DirectSlotHoldingTheSharedCombination_DoesNotBlockTheTraditionalPreference`, `DirectToTraditional_TheCaptureCombinationIsExternallyOwned_TheRollbackRestoresThePreviousState` (falha real continua falha, rollback intacto).
- Cobertura preexistente não tocada: exclusividade entre slots diretos (`HotkeyTransactionTests`/`HotkeyConflictValidatorTests`), cancelamento (`SettingsWindowCancelTests`), aviso de UI nunca obsoleto (`DirectModeStatusTests`), mensagem `WM_HOTKEY` real (`GlobalHotkeyStaleMessageTests`, Windows real).

## 68.5 Evidências

- `dotnet build CapParse.sln -c Debug`: 0 erros; 1 aviso (o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`).
- `dotnet test CapParse.sln -c Debug`: 0 falhas, **542/542 aprovados** (533 anteriores + 9 novos).
- `dotnet build CapParse.sln -c Release`: 0 erros; 1 aviso (o mesmo preexistente).
- `dotnet test CapParse.sln -c Release`: 0 falhas, **542/542 aprovados**.
- Filtro isolado dos 9 novos + 5 pré-existentes de combinação compartilhada: **14/14 aprovados**.
- **Não validado automaticamente** (exige desktop real): o cenário exato do usuário (mesma combinação nos dois modos; desativar o Direto e salvar → captura tradicional volta sem a mensagem de falha; reativar → o slot direto volta com a mesma combinação).

## 68.6 Arquivos

- Alterados: `src/CapParse/Configuration/DirectHotkeyApplier.cs` (novo método `Release`), `src/CapParse/App.xaml.cs` (nova ordem transacional em `ApplySettings` + comentários), `tests/CapParse.Tests/DirectHotkeyApplierTests.cs`, `tests/CapParse.Tests/CaptureHotkeyCoordinatorTests.cs` (6 testes + fake `SharedCombinationRegistry` + overload `Snapshot`), `docs/development.md`.
- Novos (arquivos): nenhum.
- Não alterados: `HotkeyTransaction`/`HotkeyConflictValidator` (regras do §67 intactas), `CaptureHotkeyCoordinator`, `HotkeyRecovery`, `GlobalHotkey`, `SettingsWindow` (layout e código), pipeline de captura/OCR, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY`; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.

## 68.7 Pendências

- **Validação manual** no desktop: o cenário exato do defeito (mesma combinação nos dois modos, alternar nos dois sentidos, editar a preferência tradicional com o Direto ativo).
- **Revisão do usuário** antes de qualquer commit; o trabalho acumulado (Etapas 1–5, hotfixes §64–§67 e esta §68) permanece no working tree.

---

# 69. Etapa corretiva — falha ao copiar texto após alternar para o Modo Tradicional (sessão atual, trabalho local)

Investiga e mitiga o defeito reportado: após desativar o Modo Direto, capturar com `Ctrl + Shift + X` e clicar em **Copiar texto**, a janela exibiu “Não foi possível copiar o texto. A área de transferência pode estar em uso por outro aplicativo.” — com a captura e o resultado OCR visíveis. **Sem commit, tag ou push.**

## 69.1 Diagnóstico (evidências da auditoria)

- **Os dois caminhos de cópia de texto são idênticos e corretos quanto a thread**: o clássico (`MainWindow.CopyText_Click` → `OcrTextCopier.TryCopy` → `WpfTextClipboard.SetText` → WPF `Clipboard.SetText`) roda no handler WPF (thread de UI/STA); o direto (`App.HandleDirectActionAsync` → `DirectActionRunner.RunAsync` → `await _recognize` → continuação no dispatcher WPF → `_textCopier.TryCopyText`) também roda na thread de UI. **Não há problema de apartment state** em nenhum dos dois fluxos.
- **A exceção original era descartada**: `OcrTextCopier.TryCopyText` e `CropImageCopier.TryCopy` usavam `catch` genérico e mostravam uma mensagem fixa — a mensagem da UI **não era um diagnóstico**, e a exceção exata do desktop era irrecuperável.
- **Sem evidência de regressão de código**: `MainWindow.xaml.cs`, `OcrTextCopier.cs`, `CropImageCopier.cs`, `WpfTextClipboard`/`WpfImageClipboard` estão **commitados e intocados** neste working tree; os hotfixes §67/§68 tocaram apenas validação/ordenação de hotkeys, sem nenhum envolvimento com o clipboard ou o pipeline OCR.
- **Explicação mais consistente**: lock transitório do clipboard do sistema por outro processo (gerenciadores de clipboard), durando mais que o retry interno próprio do WPF (~10×25 ms), exposto na primeira escrita de clipboard após a alternância. A exceção exata (ex.: `ExternalException` “The clipboard is in use by another application.”) só pode ser confirmada na máquina do usuário — de onde nasce o item (a) abaixo.

## 69.2 Correção (mínima, condicionada à evidência)

- **(a) Diagnóstico recuperável, sem expor detalhes ao usuário**: os `catch` dos dois copiers agora registram a **exceção original** (tipo, mensagem, HRESULT, stack) no canal opt-in existente `CAPPARSE_TRACE` (`FrozenOverlaySession.Trace`, arquivo apontado pela variável de ambiente; sem a variável, nada é escrito). A mensagem de interface é inalterada. Com `CAPPARSE_TRACE=<arquivo>`, a reprodução do usuário captura a exceção exata.
- **(b) Retry limitado e específico** (novo `UI/ClipboardWritePolicy.cs`): a escrita no clipboard (`SetText`/`SetImage`) passa por `WriteWithRetry` — no máximo **3 tentativas** com **150 ms** entre elas (mesma forma do retry interno do próprio WPF; espera total limitada a ~300 ms, nunca indefinida). **Só** a falha reconhecida de lock de clipboard (`ExternalException`/`COMException` cuja mensagem nomeie o clipboard) é repetida; **qualquer outra exceção falha imediatamente na primeira tentativa** — o retry não mascara nem adia bug real. Falha persistente após as tentativas continua sendo reportada com a mensagem de sempre.
- Aplicado nos dois pontos de escrita: `OcrTextCopier.TryCopyText` (texto — o botão “Copiar texto” e a ação direta CopyText) e `CropImageCopier.TryCopy` (imagem — o botão “Copiar imagem” e a ação direta CopyImage), que têm o mesmo mecanismo e a mesma causa transitória.
- Não alterado: nenhum mecanismo de hotkey, o pipeline de captura/OCR, o layout, as regras de conflito/transação do §67/§68, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY`.

## 69.3 Testes de regressão (12 novos, todos com fakes — nenhum toca o clipboard real)

- `ClipboardWritePolicyTests` (6, novos): sucesso na 1ª tentativa (1 chamada); falha transitória → sucesso no retry (3 chamadas); falha transitória persistente → rethrow após exatamente `MaxAttempts`; exceção não-clipboard → rethrow imediato (1 chamada); `IsTransientClipboardFailure` casa `ExternalException`/`COMException` de clipboard e rejeita tudo o mais (mensagem sem “clipboard”, exceções não-COM que mencione clipboard, `OutOfMemoryException`).
- `OcrTextCopierTests` (3, novos): lock transitório → `TryCopy` succeeds (3 tentativas); lock persistente → falha com a mensagem de sempre após `MaxAttempts`; exceção não-clipboard → falha na 1ª tentativa (sem retry).
- `CropImageCopierTests` (3, novos): os mesmos três cenários para a escrita de imagem.
- O que depende de Windows real (não coberto automaticamente): o `WpfTextClipboard`/`WpfImageClipboard` de verdade (WPF `Clipboard`), o comportamento real do lock de clipboard de outro processo e o conteúdo do log `CAPPARSE_TRACE` na máquina do usuário.

## 69.4 Evidências

- `dotnet build CapParse.sln -c Debug`: 0 erros; 1 aviso (o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`).
- `dotnet test CapParse.sln -c Debug`: 0 falhas, **554/554 aprovados** (542 anteriores + 12 novos).
- `dotnet build CapParse.sln -c Release`: 0 erros; 1 aviso (o mesmo preexistente).
- `dotnet test CapParse.sln -c Release`: 0 falhas, **554/554 aprovados**.
- Filtro isolado dos 12 novos: **12/12 aprovados**.

## 69.5 Arquivos

- Novos: `src/CapParse/UI/ClipboardWritePolicy.cs`, `tests/CapParse.Tests/ClipboardWritePolicyTests.cs`.
- Alterados: `src/CapParse/UI/OcrTextCopier.cs` (retry + trace da exceção original), `src/CapParse/UI/CropImageCopier.cs` (idem), `tests/CapParse.Tests/OcrTextCopierTests.cs`, `tests/CapParse.Tests/CropImageCopierTests.cs`, `docs/development.md`.
- Não alterados: hotkeys (`HotkeyTransaction`, `CaptureHotkeyCoordinator`, `DirectHotkeyApplier`, `GlobalHotkey`), pipeline de captura/OCR, `SettingsWindow`, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY`; nenhum processo do usuário foi encerrado; `C:\Dev\CapParse` não foi tocado.

## 69.6 Pendências

- **Validação manual no desktop**: (1) repetir o cenário exato (desativar o Direto → `Ctrl + Shift + X` → selecionar → Copiar texto) — com o retry, um lock transitório de outro aplicativo deve deixar de falhar; (2) se a falha persistir, reproduzir com `CAPPARSE_TRACE=<arquivo>` definido — o log passará a conter a exceção original exata (`OcrTextCopier: ...`), permitindo nomear a causa real com evidência.
- **Revisão do usuário** antes de qualquer commit; o trabalho acumulado (Etapas 1–5, hotfixes §64–§68 e esta §69) permanece no working tree.

---

# 70. Refinamento — bandeja: "Capturar" desabilitado no Modo Direto (sessão atual, trabalho local)

Implementa o refinamento solicitado: quando o Modo Direto está ativo, a opção **"Capturar"** do menu de contexto do ícone da bandeja fica visualmente desabilitada e não pode iniciar uma captura tradicional; no Modo Tradicional o comportamento permanece inalterado. O trabalho acumulado das Etapas 1–5 e dos estágios corretivos/hotfixes §64–§69 foi preservado integralmente. **Sem commit, tag ou push.**

## 70.1 Diagnóstico (estado antes da mudança)

- O menu da bandeja era montado em `App.CreateTrayIcon()` com um `WinForms.ContextMenuStrip` de três itens ("Capturar", "Configurações", "Sair"); o item "Capturar" chamava `StartCapture()` **diretamente, sem nenhum guard de modo** — ao contrário do callback do hotkey tradicional (`OnTraditionalCaptureHotkey`), que já validava `HotkeyTransaction.TraditionalCaptureAllowed(comitado, pendente)`.
- A fonte de verdade do modo efetivamente ativo é a dupla já existente: `AppSettings.DirectModeEnabled` (comitado) + `_settingsPendingDirectMode` (pendente da `SettingsWindow` aberta), lidos pelo guard puro `HotkeyTransaction.TraditionalCaptureAllowed` — a mesma semântica que suspende/restaura o hotkey tradicional (`CaptureHotkeyCoordinator`).
- Consequência do gap: em Modo Direto o item "Capturar" aparecia habilitado e um clique nele iniciava o fluxo tradicional (overlay + OCR + janela de resultado), contradizendo o modo de operação escolhido.

## 70.2 Implementação

- **`src/CapParse/UI/TrayMenu.cs` (novo)**: o menu de contexto da bandeja extraído em uma pequena classe (mesmo padrão dos wrappers testáveis do projeto — `SingleInstanceGuard`, `GlobalHotkey`): os três itens como `ToolStripMenuItem` com callbacks injetados e o estado do item "Capturar" exposto via `SetCaptureEnabled(bool)`. O `NotifyIcon` permanece no `App` (que anexa `TrayMenu.Menu` a ele): a classe não tem efeitos de shell próprios e é testável em thread STA sem o aplicativo.
- **`src/CapParse/App.xaml.cs`**:
  - `CreateTrayIcon()` monta o `TrayMenu` com o callback de captura apontando para o **mesmo ponto de entrada guardado** do hotkey tradicional e aplica o estado inicial do item conforme o modo em vigor no startup.
  - `OnTraditionalCaptureHotkey` → renomeado para `TryStartTraditionalCapture`: agora é o ponto de entrada único da captura tradicional (hotkey global **e** item "Capturar" da bandeja), validando `HotkeyTransaction.TraditionalCaptureAllowed` antes de `StartCapture()` — um clique stale, um callback antigo ou qualquer outro caminho equivalente nunca inicia uma captura tradicional com o Modo Direto em vigor (o estado visual e a ação não podem divergir).
  - `UpdateTrayCaptureItem()`: sincroniza o `Enabled` do item com o modo efetivamente ativo; chamado em todos os pontos em que o modo comitado ou pendente muda: `CreateTrayIcon` (startup), `CommitSettings` (salvar as configurações — inclui a escolha do modo na primeira execução), `SettingsWindowPendingDirectModeChanged` (toggle pendente) e `SettingsWindowClosed` (cancelar/fechar — o pendente volta ao comitado, sem mudança permanente).
- **`docs/ui.md` §4**: o item "Capturar" passa a documentar o estado desabilitado no Modo Direto e o ponto de entrada guardado compartilhado com o hotkey.
- Não alterado: os atalhos diretos e suas ações (copiar/OCR/salvar), o OCR, o clipboard, o salvamento, o Modo Tradicional, os demais itens da bandeja (Configurações/Sair), a semântica transacional das configurações; `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` preservados.

## 70.3 Testes de regressão (5 novos, itens WinForms reais em thread STA)

- `TrayMenuTests` (novos): o item "Capturar" habilitado por padrão; `SetCaptureEnabled(false)` desabilita (e `true` reabilita); o clique no item habilitado dispara o callback de captura; com o item desabilitado os itens Configurações/Sair continuam disparando seus callbacks (e o de captura não dispara); os três itens existem na ordem projetada.
- O guard de modo em si (`TraditionalCaptureAllowed`: comitado × pendente) já estava coberto por `HotkeyTransactionTests` — o estado do item da bandeja é exatamente esse guard, sem segunda representação do modo.
- **Não coberto automaticamente** (limitação da infraestrutura atual): a wiring no `App` (quais eventos de configuração disparam `UpdateTrayCaptureItem`) e o menu renderizado no tray real — o `App` não pode ser instancado no processo de testes (WPF permite uma única `Application` por processo, e o `OnStartup` tem efeitos de sistema: mutex de instância única, janelas, tray, hotkeys). O "clique em item desabilitado não dispara" é comportamento nativo do `ToolStripMenuItem` desabilitado no dropdown (a rejeição de seleção é feita pelo próprio WinForms), verificado manualmente.

## 70.4 Evidências

- Baseline pré-mudança (Debug): **554/554 aprovados** — o build e a suíte concluíram antes da criação de qualquer arquivo novo desta sessão (verificado por timestamps dos logs), logo medem o working tree das Etapas 1–5 + §64–§69 intacto.
- `dotnet build` + `dotnet test` **Debug**: 0 erros, **559/559 aprovados** (554 anteriores + 5 novos); `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **559/559 aprovados**; apenas o aviso preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs` — nenhum aviso novo.
- `git status`/diff inspecionados: apenas os arquivos desta seção + as alterações locais preexistentes (intactas); nenhum comando Git destrutivo; `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` presentes no código; nenhum processo do usuário encerrado; `C:\Dev\CapParse` não foi tocado.
- **Pendente no desktop real (usuário)**: (1) no Modo Direto ativo — o item "Capturar" acinzentado no menu da bandeja (clique nele não inicia captura) e Configurações/Sair funcionando; (2) abrir Configurações e ativar o Modo Direto pendente — o item desabilita em tempo real, sem salvar; (3) cancelar a janela — o item volta ao estado do modo comitado; (4) salvar a alternância (direto ↔ tradicional) — o item acompanha sem reinício; (5) no Modo Tradicional — "Capturar" habilitado e iniciando o fluxo convencional.

## 70.5 Arquivos

- Novos: `src/CapParse/UI/TrayMenu.cs`, `tests/CapParse.Tests/TrayMenuTests.cs`.
- Alterados: `src/CapParse/App.xaml.cs` (menu da bandeja via `TrayMenu`, ponto de entrada guardado compartilhado, sincronização do item nos pontos de mudança de modo), `docs/ui.md` (§4), `docs/development.md` (esta seção + §50).
- Não alterados: `HotkeyTransaction`, `CaptureHotkeyCoordinator`, `DirectHotkeyApplier`, `GlobalHotkey`, `SettingsWindow`, pipeline de captura/OCR, clipboard, salvamento; nenhuma dependência adicionada.

## 70.6 Pendências e observação

- **Validação manual no desktop** dos cinco cenários listados em §70.4 antes de qualquer commit.
- **Observação (fora de escopo, não implementado)**: a retry após falha de captura (`StartCapture()` sem ação no `catch` do fluxo) executaria o fluxo tradicional se disparada durante uma captura direta em falha — caminho raro (falha de captura GDI em Modo Direto + usuário clica OK) e pré-existente a esta sessão; não foi modificado porque o refinamento cobre os gatilhos externos (item da bandeja e hotkey), não a continuação de uma captura que o próprio usuário acabou de iniciar. Candidato a estágio futuro, se o cenário for considerado relevante.

---

# 71. Validação manual da primeira execução — Fases 3A/3B (sessão do usuário, trabalho local)

Registra a validação manual da experiência de primeira execução (escolha do modo na `FirstRunWindow`, §63) executada pelo usuário no binário Debug (`src/CapParse/bin/Debug/net8.0-windows/CapParse.exe`) sobre o working tree das Etapas 1–5 + §64–§70. O rearme da primeira execução entre os cenários usou o procedimento documentado (arquivo de configurações ausente), sempre com o aplicativo encerrado. **Sem commit, tag ou push**: todo o trabalho permanece no working tree.

## 71.1 Cenários e resultados

| Teste | Resultado | Evidência |
|---|---|---|
| A1 — tela completa, sem cortes | OK | Confirmação visual do usuário; nenhuma ressalva relatada. |
| A2 — “Agora não” | OK | A apresentação fechou normalmente, sem crash; o app continuou utilizável e Capturar permaneceu habilitado na bandeja. Configuração: `FirstRunPresented: true`, `DirectModeEnabled: false`, slots diretos `null`. |
| A3 — “Modo Direto” | OK com ressalva | A apresentação fechou, o modo persistiu após reiniciar e Capturar ficou desabilitado. Configuração: `DirectModeEnabled: true`; os três slots diretos permaneceram `null`, sem atalhos criados automaticamente. A notificação de bandeja não apareceu. |
| A4.1 — Enter, opção Tradicional | OK | Tradicional estava selecionado por padrão; a apresentação fechou sem crash e o app permaneceu funcional. Configuração: `FirstRunPresented: true`, `DirectModeEnabled: false`, slots diretos `null`. |
| A4.2 — fechamento por X/Esc | OK | Fechamento sem crash; app funcional; `Ctrl+Shift+X`, captura e bandeja testados com sucesso. Configuração: `FirstRunPresented: true`, `DirectModeEnabled: false`, slots diretos `null`. |

A coluna de evidência combina o relato do usuário (comportamento de interface) com a inspeção somente leitura do `settings.json` em `%LOCALAPPDATA%\CapParse\`, feita sempre com o aplicativo encerrado (persistência).

**Conclusão:** a validação manual da primeira execução está concluída; os cinco cenários tiveram resultado positivo, com a ressalva de notificação documentada em §71.3.

## 71.2 Estado no encerramento da validação

- **Estado de configuração após A2**: `settings.json` recriado pelo app em estado de instalação tradicional; primeira execução concluída; Modo Tradicional ativo; `CaptureHotkey: Ctrl + Shift + X`; slots diretos nulos.
- **Estado do repositório**: HEAD `e225eb6`; working tree com 20 arquivos modificados (`M`) e 25 não rastreados (`??`), conforme o relatório consolidado. Nenhum código, teste, documentação, versão ou arquivo de build foi alterado durante as fases 3A/3B; nenhuma operação Git mutante, build ou teste foi executado nessas fases.

## 71.3 Pendência — notificação de bandeja (investigação em aberto, causa não confirmada)

No A3 (escolha de “Modo Direto” na primeira execução), a notificação de bandeja ("Modo Direto ativado. Configure os atalhos em Configurações para usá-lo.") **não apareceu**, embora o código chame `ShowTrayNotification` incondicionalmente após o `ApplySettings` na escolha `Direct` — com o `NotifyIcon` criado e visível no startup, antes da apresentação. O ícone da bandeja estava funcional (o usuário observou o item "Capturar" desabilitado) e o arquivo confirma o commit do modo (`DirectModeEnabled: true` persistido).

### 71.3.1 Sessão de diagnóstico (trace `capparse-trace-a3.log` — evidência recolhida)

O trace do cenário A3 existia em `%TEMP%\capparse-trace-a3.log` e trouxe a linha do tempo exata (timestamps de ms já gravados pelo canal `CAPPARSE_TRACE`):

```text
16:33:01.409  App: CAPPARSE_TRACE active
16:33:03.512  ShowTrayNotification: calling ShowBalloonTip (title 'CapParse', icon Info, duration 3000 ms)
16:33:03.513  ShowTrayNotification: ShowBalloonTip returned (title 'CapParse')
16:33:03.513  TrayIcon: BalloonTipShown (shell displayed the balloon)
16:33:03.733  TrayIcon: BalloonTipClosed
16:33:03.733  TrayIcon: BalloonTipClosed
```

**Confirmado por código + trace:**
- Uma única chamada de `ShowBalloonTip` no processo (a chamada é a única de `ShowTrayNotification`, e o log mostra uma só).
- O shell reportou a exibição (`BalloonTipShown`) no mesmo milissegundo em que `ShowBalloonTip` retornou.
- Dois eventos `BalloonTipClosed`, **no mesmo milissegundo**, 220 ms após a exibição — muito abaixo do timeout de 3000 ms: o fechamento **não** foi o timeout natural.
- O ícone existia e era visível (nenhuma linha de "dropped" por ícone ausente/oculto) e nenhuma exceção foi absorvida (nenhuma linha "threw").
- O fechamento **não** foi substituição por um segundo balão (apenas uma chamada de exibição no log) nem ação do app: o único caminho que oculta/descreta o ícone é `ExitApplication` (menu "Sair"), e a aplicação seguiu em execução após o balão (o modo foi persistido e a sessão continuou).
- A atualização do tooltip (`UpdateTrayTooltip` → `NIM_MODIFY`) ocorre **antes** da exibição do balão (`ApplySettings` → `CommitSettings`), portanto não pode fechá-lo.

**Gap de evidência no trace a3:** `BalloonTipClicked` **não estava inscrito** — um clique do usuário no balão seria invisível no log. Um clique é a única explicação inofensiva para um fechamento precoce, mas (a) 220 ms é um intervalo muito curto para o usuário localizar e clicar o balão e (b) um clique produziria um único fechamento, não dois no mesmo milissegundo. O log a3 não confirma nem excluiria o clique.

**Hipóteses remanescentes (não conclusões):**
- H1 — o shell do Windows (máquina: Windows 11 24H2, build 26200) fechou o balão legado (`NIF_INFO`, `uVersion=0`) precocemente, desrespeitando o timeout de 3000 ms, e emitiu duas notificações de fechamento para um único balão (particularidade conhecida de relatórios em Windows 10/11; não confirmada por código/trace neste repositório — a busca web não estava disponível nesta sessão).
- H2 — o usuário clicou no balão (invisível no log a3 por falta da inscrição `BalloonTipClicked`; improvável pelos intervalos, não excludível).
- H3 — um broadcast do shell (`WM_SETTINGCHANGE`/`WM_DISPLAYCHANGE`/`WM_TASKBARCREATED`) fez o WinForms remover e re-adicionar o ícone da bandeja (comportamento da implementação do `NotifyIcon` para sobreviver a reinícios da taskbar), e a re-adicionar fechou o balão em exibição.

### 71.3.2 Instrumentação adicional adicionada nesta sessão (somente diagnóstico, opt-in via `CAPPARSE_TRACE`)

- Inscrição de `BalloonTipClicked` em `CreateTrayIcon` (distingue H2: fecha por clique).
- Linhas de ciclo de vida do ícone: `TrayIcon: created (visible)` na criação e `TrayIcon: hidden and disposed (application exit)` em `ExitApplication` (confirma/exclude recriação ou descarte do lado do app).
- Janela de mensagem oculta (`TrayBroadcastTraceWindow`, criada **apenas** quando `CAPPARSE_TRACE` está definido) que registra os broadcasts `WM_SETTINGCHANGE` (com o nome da configuração), `WM_DISPLAYCHANGE` e `WM_TASKBARCREATED` (distingue H3: re-adicionar do ícone pelo WinForms).
- Sem alteração de comportamento, sem nova dependência; o canal continua inativo sem a variável de ambiente.

**Validação executada nesta sessão:** `dotnet build` — 0 erros (1 aviso preexistente xUnit2020); `dotnet test` (Debug) — **565/565 aprovados**. Execução curta de ~15 s do executável Debug com `CAPPARSE_TRACE` ativo: o canal registrou `App: CAPPARSE_TRACE active` e `TrayIcon: created (visible)`; nenhum broadcast chegou na janela de observação (desktop ocioso) e **nenhum balão foi exibido** — com as configurações atuais (`FirstRunPresented: true`, `DirectModeEnabled: true`, nenhum slot direto) não existe caminho para um balão, e o cenário a3 (janela de primeira execução) não pode ser re-executado sem alterar `settings.json` (proibido nesta tarefa). `settings.json` intacto (SHA-256 idêntico antes/depois: `700EE5EF…90`).

### 71.3.3 O que o próximo trace discrimina (e o que falta)

Com a instrumentação de 71.3.2, a próxima ocorrência natural de um balão (ex.: feedback de ação direta, ou nova primeira execução) com `CAPPARSE_TRACE` ativo resolve a trindade:
- linha `BalloonTipClicked` antes do fechamento → H2 (clique do usuário);
- linha de broadcast logo antes do fechamento → H3 (re-adicionar do ícone);
- linha `hidden and disposed (application exit)` antes do fechamento → fechamento pelo encerramento do app;
- **nenhuma** dessas linhas, com fechamento precoce (≪ 3000 ms) e/ou duplo → H1 (fechamento precoce do balão legado pelo shell do Windows 10/11) — a causa remanescente, coerente com os 220 ms observados e o duplo fechamento no mesmo milissegundo do trace a3.

**Falta para encerrar a investigação:** um trace com a nova instrumentação cobrindo a exibição de um balão (não reproduzível nesta sessão pelas restrições acima). A correção só deve ser proposta após essa evidência (ex.: se H1 for confirmada, candidatas seriam usar o `ShowBalloonTip` com timeout maior, reexibir o balão, ou migrar o feedback para um canal não dependente do balão — decisão de produto, fora do escopo desta investigação diagnóstica).


---

# 72. Confirmação visual própria após captura — toast do CapParse (sessão atual, trabalho local)

Implementa a confirmação visual **própria** do CapParse para comunicar o resultado real de uma operação de captura, **sem depender do balão da bandeja** (`NotifyIcon.ShowBalloonTip`) — fire-and-forget e observado fechando precocemente nesta máquina (§71.3). O balão é mantido como **feedback secundário** (implementação legada não removida), nunca como confirmação principal. O trabalho acumulado (Etapas 1–5, §64–§71, incluindo a instrumentação de diagnóstico) foi preservado integralmente. **Sem commit, tag ou push.**

## 72.1 Diagnóstico do fluxo antes da implementação

- **Modo Direto**: o `DirectActionRunner` já decidia, para cada ação, o feedback real (sucesso/inf/falha + mensagem — `DirectFeedback`), e o `App.OnDirectFeedback` o apresentava **apenas como balão de bandeja** (`ShowTrayNotification` → `ShowBalloonTip(3000, ...)`). Como o balão pode ser perdido (§71.3), a confirmação da ação (ex.: "Imagem salva.") era efetivamente inexistente para o usuário.
- **Modo Tradicional**: o callback de fechamento da sessão de captura (`StartCapture`) chamava `RecognizeCropAsync(crop)` (com crop) ou apenas `PublishOcrState()` (cancelada) — **nenhuma confirmação** era emitida: com a janela principal oculta (o app vive na bandeja), nada informava que a captura terminou.
- **Falha de captura**: o `catch` do `StartCapture` já mostrava um `MessageBox` (feedback suficiente; um toast sobre o diálogo seria ruído).
- **Consulta posterior**: não existia — o tooltip da bandeja era estático ("CapParse", ou o nudge do Modo Direto sem atalhos do trabalho local anterior).
- O app já tinha os ingredientes para uma apresentação própria: tema por tokens em `Application.Resources` (`ThemeService`), fonte de ícones do sistema (a `MainWindow` usa `Segoe Fluent Icons, Segoe MDL2 Assets` no botão de engrenagem) e `SystemParameters.WorkArea` (já usado pela `FirstRunWindow`).

## 72.2 Decisão de mensagem (pura, testável) — `CaptureConfirmation` + `CaptureConfirmationPolicy`

Novo modelo em `src/CapParse/UI/CaptureConfirmation.cs`:
- `CaptureConfirmation(kind, message)` — o resultado confirmado: `Success` | `Info` | `Failure` + mensagem curta. Só existe para resultado **real**: cancelamento não gera confirmação; mensagens só são produzidas depois que a operação terminou (cópia escrita, arquivo salvo, captura falhou).
- `CaptureConfirmationPolicy`:
  - fluxo tradicional: com crop → `Success, "Captura pronta"` (a imagem está na janela de resultado; a mensagem não alega OCR — que ainda roda — nem arquivo — que esse modo nunca escreve); sem crop (cancelada/vazia) → `null` (silêncio); falha da captura → `Failure, "Falha na captura"`.
  - fluxo direto: `CaptureConfirmation.FromDirectFeedback` converte o `DirectFeedback` do runner 1:1 (sucesso→sucesso, info→info, erro→falha), preservando a mensagem exata — "Imagem salva." nunca vira "Imagem copiada.".
- A decisão ficou separada da apresentação: o mesmo `CaptureConfirmation` alimenta o toast (canal primário), o tooltip da bandeja (consulta posterior) e, onde existir, o balão secundário — os canais não podem divergir sobre o resultado.

## 72.3 Apresentação — `CaptureToastWindow` + `CaptureToastPresenter`

- **`CaptureToastWindow`** (`src/CapParse/UI/CaptureToastWindow.cs`): janela WPF pequena com tema por tokens (`SurfaceBrush`/`BorderBrush`; glifo por kind — check/info/erro — colorido com `SuccessBrush`/`TextSecondaryBrush`/`ErrorBrush`; sombra suave para se separar do conteúdo atrás), `WindowStyle=None` + `AllowsTransparency` (sem flash preto), `ShowInTaskbar=false`, `ShowActivated=false` + `Focusable=false` (**não rouba foco**), `IsHitTestVisible=false` (**não captura mouse/teclado**), `Topmost`, `WindowStartupLocation=Manual` ancorada no canto inferior direito da **work area do monitor primário** (onde vive a bandeja; `SystemParameters.WorkArea` é reportado em DIP do monitor primário — o mesmo espaço de coordenadas dos `Left`/`Top` da janela —, sem conversão de DPI, correto em qualquer escala; a região capturada fica livre). Entrada/saída são fades de opacidade (120/150 ms); auto-hide após 3 s por `DispatcherTimer` na thread da UI (a interface é sempre atualizada na thread certa). Uma única instância, criada sob demanda pelo `App` e reutilizada: uma nova confirmação **substitui** a atual no mesmo lugar (troca de conteúdo + restart do timer; um fade-out em curso é cancelado pela substituição), então uma mensagem antiga nunca sobrevive a um resultado mais novo e nunca há segunda janela. O `App` a fecha no `ExitApplication` (e rede de segurança em `OnExit`) — nunca sobrevive ao processo.
- **`CaptureToastPresenter`** (`src/CapParse/UI/CaptureToastPresenter.cs`): a máquina de estados do toast (mensagem em tela, visível, substituição, auto-hide) **sem janela, sem dispatcher, sem relógio** — é o que os testes exercem; a janela é apenas a sua apresentação (chrome, fade, timer real). A separação foi motivada por um problema real desta sessão: mostrar uma janela WPF em teste unitário na suíte paralela a liga ao `Application` do processo (criado por outras classes de teste em outra thread), cujo shutdown (`OnLastWindowClose` ao fechar a última janela) invalida a janela a partir de outra thread — os testes de overlay sobrevivem porque afirmam via Win32 (`IsWindowVisible`), não `IsVisible` do WPF. A extração torna o comportamento testável sem esse acoplamento e sem timers reais.
- **Instrumentação**: novas linhas `CAPPARSE_TRACE` — `Confirmation: toast shown (...)` e `Confirmation: recorded for the tray tooltip (...)`; o canal e o `CAPPARSE_NO_OVERLAY` foram preservados.

## 72.4 Integração no `App` (pontos exatos)

- `OnDirectFeedback` (Modo Direto): agora chama `ShowConfirmation(FromDirectFeedback(feedback))` **e** mantém o `ShowTrayNotification` (balão secundário). O runner e a política de salvamento (manual/automática) não mudaram — o toast só apresenta o que a ação realmente produziu: cancelamento do diálogo de salvamento segue em silêncio; falha de salvamento automático vira `Failure` com a mensagem real (nunca "sucesso total").
- Callback de fechamento da sessão (Modo Tradicional): com crop → `ShowConfirmation(ForTraditionalCapture(true))` ("Captura pronta"); sem crop (cancelada) → **nada** (nenhuma mensagem de sucesso para operação cancelada).
- `catch` do `StartCapture` (falha da captura): `NoteConfirmation(ForFailedCapture())` — registra no tooltip (consulta posterior verdadeira) **sem** toast, porque o `MessageBox` existente já é o feedback visual dessa falha.
- **Tooltip da bandeja (consulta posterior)**: `DirectModeStatus.TrayTooltip(mode, slots, lastConfirmation)` — prioridade fixa: (1) nudge do Modo Direto sem atalhos (nunca enterrado por um resultado antigo); (2) `CapParse — última: {mensagem}` do último resultado confirmado (sempre substitui a linha anterior — uma falha nunca deixa um sucesso antigo de pé); (3) `CapParse`. `App.UpdateTrayTooltip` passa a incluir `_lastConfirmation?.Message` e é chamado a cada confirmação. O limite de 127 caracteres do shell é respeitado (testado com as mensagens reais mais longas).
- `settings.json`, atalhos, modos, overlays: **inalterados**.

## 72.5 Testes de regressão (26 novos)

- `CaptureConfirmationTests` (9): tradicional com crop → sucesso "Captura pronta"; cancelada → `null` (sem mensagem); falha → sempre `Failure`, nunca sucesso; a mensagem "pronta" não alega arquivo salvo; conversão `DirectFeedback`→`CaptureConfirmation` preserva a mensagem e mapeia os kinds (3 casos); mensagens distintas de salvar/copiar não se confundem; ação falha → `Failure`; `null` → throws.
- `CaptureToastPresenterTests` (7): estado inicial oculto sem mensagem; `Present` mostra; segundo `Present` substitui no lugar (mensagem antiga fora); falha substitui sucesso; auto-hide oculta mantendo a última mensagem; `Present` após auto-hide reexibe (reuso, nunca recriação); `null` → throws.
- `CaptureToastWindowTests` (2, thread STA, janela construída — nunca mostrada): não rouba foco (`ShowActivated=false`, `Focusable=false`), não aparece na taskbar, não recebe input (`IsHitTestVisible=false`), `Topmost`, posicionamento manual, transparente sem chrome; janela nova inicia oculta sem mensagem.
- `DirectModeStatusTests` (tooltip, 3-arg — 8): nudge × slots × último resultado; nomeia o último resultado; nudge tem prioridade sobre o último resultado; o tooltip carrega exatamente o último (a falha remove o sucesso anterior); limite de 127 caracteres do nudge e com as 4 mensagens reais.
- Os 8 critérios do enunciado: (1) sucesso → mensagem correta ✔ (policy + presenter + runner); (2) falha → sem mensagem de sucesso ✔; (3) cancelamento → sem mensagem ✔; (4) salvamento × clipboard não se confundem ✔ (mensagens preservadas); (5) Direct Mode respeita a política de salvamento ✔ (runner inalterado, coberto por `DirectActionRunnerTests`); (6) sucessivos não deixam mensagem antiga ✔ (substituição no mesmo lugar + tooltip com um único resultado); (7) tooltip representa o resultado correto ✔; (8) lógica testável sem timers reais/interação com o Windows ✔ (presenter puro; janela só por propriedades).
- **Não coberto automaticamente** (limitação da infraestrutura): o comportamento na tela real (fade in/out, canto da work area, auto-hide de 3 s, não roubar o foco do app ativo em uso real) e a wiring no `App` (o `App` não pode ser instancado no processo de testes — WPF permite uma única `Application` por processo, e o `OnStartup` tem efeitos de sistema) — ambos ficam na validação manual (§72.7).

## 72.6 Evidências

- Baseline pré-mudança: working tree com as alterações locais de §71.3 (instrumentação de diagnóstico) intactas; as 26 adições desta sessão levaram a suíte de 565 para **591** testes.
- `dotnet build` + `dotnet test` **Debug**: 0 erros, **591/591 aprovados**; repetido 2× sem falhas (as falhas intermediárias desta sessão foram dos testes próprios — mostrar janela WPF na suíte paralela acopla ao `Application` de outras classes; resolvido pela extração do presenter, §72.3).
- `dotnet build -c Release` + `dotnet test -c Release`: 0 erros, **591/591 aprovados**; 1 aviso preexistente (xUnit2020 em `OcrCollectionGeneratorTests.cs`) — nenhum aviso novo.
- Smoke do executável Debug com `CAPPARSE_TRACE` (caminho Windows válido): `App: CAPPARSE_TRACE active` + `TrayIcon: created (visible)`; ~15 s sem crash e sem janelas órfãs; o processo de teste foi encerrado; nenhum processo do usuário foi encerrado.
- `settings.json` intacto (SHA-256 idêntico antes/depois: `79C581D9…26`); nenhum commit, tag ou push; `C:\Dev\CapParse` não foi tocado.

## 72.7 Validação manual pendente (usuário, desktop real)

**Desfecho:** a validação subsequente do usuário (registrada em §77.1) confirmou os cenários centrais — toasts nos dois modos, substituição em capturas consecutivas, nenhum erro ou notificação duplicada; os itens específicos que não foram reexeridos continuam listados abaixo.

1. **Modo Tradicional**: `Ctrl+Shift+X` → selecionar → o toast "Captura pronta" aparece no canto inferior direito **sem roubar o foco** do app ativo e some sozinho (~3 s); com a janela principal visível, o resultado continua aparecendo nela (o toast não a substitui).
2. **Operação cancelada** (Esc na seleção): nenhum toast.
3. **Modo Direto** (ativar em Configurações + configurar um slot): a ação mostra o toast com a mensagem real ("Imagem copiada." / "Texto copiado." / "Imagem salva."); falha de salvamento (pasta inválida na política automática) → toast de falha, nunca sucesso; cancelamento do diálogo (política manual) → silêncio.
4. **Capturas consecutivas**: o toast de uma operação substitui o da anterior (nunca dois toasts, nunca mensagem antiga).
5. **Tooltip da bandeja**: após uma operação, o tooltip do ícone mostra "CapParse — última: {resultado}" e é atualizado a cada nova operação; no Modo Direto sem atalhos, o nudge continua tendo prioridade.
6. **Multi-monitor/DPI**: o toast aparece no canto inferior direito do monitor **primário** (onde está a bandeja), em qualquer escala; sem flash preto nem janela fantasma ao aparecer/desaparecer.
7. **Encerramento**: "Sair" da bandeja não deixa janela de toast órfã.
8. O balão secundário, quando o shell o exibe, pode aparecer junto (paridade com o comportamento anterior) — a confirmação principal é o toast.

## 72.8 Arquivos

- Novos: `src/CapParse/UI/CaptureConfirmation.cs` (modelo + policy), `src/CapParse/UI/CaptureToastPresenter.cs` (máquina de estados), `src/CapParse/UI/CaptureToastWindow.cs` (apresentação), `tests/CapParse.Tests/CaptureConfirmationTests.cs`, `tests/CapParse.Tests/CaptureToastPresenterTests.cs`, `tests/CapParse.Tests/CaptureToastWindowTests.cs`.
- Alterados: `src/CapParse/App.xaml.cs` (toast como canal primário; `ShowConfirmation`/`NoteConfirmation`; tooltip com o último resultado; fechamento do toast no encerramento), `src/CapParse/Configuration/DirectModeStatus.cs` (`TrayTooltip` com o último resultado), `src/CapParse/UI/DirectActionRunner.cs` (comentários do canal de apresentação), `tests/CapParse.Tests/DirectModeStatusTests.cs`, `docs/development.md` (esta seção + §50).
- Não alterados: pipeline de captura/OCR, `FrozenOverlaySession`/overlays, hotkeys (`HotkeyTransaction`, `CaptureHotkeyCoordinator`, `DirectHotkeyApplier`, `GlobalHotkey`), `SettingsWindow`, `FirstRunWindow`, `settings.json`; a implementação legada de `ShowBalloonTip()` foi mantida (feedback secundário); nenhuma dependência adicionada.

## 72.9 Status da investigação do `ShowBalloonTip` (inalterado)

A investigação de §71.3 permanece **aberta**: a causa do fechamento precoce/duplo do balão (H1/H2/H3) não foi comprovada; a instrumentação opt-in (`CAPPARSE_TRACE`: `BalloonTipShown/Closed/Clicked`, broadcasts `WM_*`, ciclo de vida do ícone) continua no código para o próximo trace natural. Esta sessão **não reabriu** essa investigação e **não** implementou notificações modernas do Windows; ela tornou o balão irrelevante para a confirmação crítica — o resultado agora é comunicado pelo canal próprio —, mas o balão segue como feedback secundário e a análise da causa segue pendente de evidência. (A partir da sessão §73, o balão deixou de espelhar o resultado das operações de captura — ele ficou apenas no aviso de primeira execução; o restante desta seção descreve o estado da sessão §72.)

---

# 73. Correção dos canais de confirmação — overlay único nos dois modos (sessão atual, trabalho local)

Corrige a inconsistência reportada na validação manual da confirmação visual própria (§72): **dois overlays** no Modo Direto (um pequeno e um grande, com a mesma mensagem, o grande sobre o pequeno) e, no Modo Tradicional, **apenas o overlay pequeno** — com a percepção de que o "grande" (supostamente a confirmação própria) não aparecia. O trabalho anterior (§§64–§72, incluindo a instrumentação de §71.3) foi preservado integralmente. **Sem commit, tag ou push.**

## 73.1 Relatório do usuário

| Teste | Resultado reportado |
|---|---|
| T1 — Captura concluída no Modo Tradicional | Pendente devido à inconsistência visual |
| T2–T5 (foco, auto-hide, cancelamento, capturas consecutivas) | Aprovados |
| Modo Direto | Funciona, mas exibe dois overlays sobrepostos com a mesma mensagem |

Observações: o overlay pequeno aparece nos dois modos; no Modo Direto o grande aparece sobre o pequeno; no Modo Tradicional o grande não aparece; as mensagens dos dois overlays no Modo Direto são iguais.

## 73.2 Causa raiz (provada por código, sem presumir origem pelo tamanho)

O código tem exatamente dois mecanismos visuais de confirmação pós-operação:

1. **O toast próprio do CapParse** (`CaptureToastWindow`): cartão pequeno, arredondado, com o tema do app (glifo + mensagem), ancorado no canto inferior direito da work area do monitor primário (24 px da borda). É a "confirmação visual própria" do §72 — ou seja, **o overlay pequeno é a confirmação própria**, não o grande.
2. **O balão legado do Windows** (`NotifyIcon.ShowBalloonTip` via `ShowTrayNotification`): cartão de notificação do shell, maior, ancorado junto ao ícone da bandeja (canto inferior direito) — desenhado pelo shell, portanto sobre as janelas do app.

O grafo de apresentação por operação, no estado corrigido:

| Operação | Canais que apresentavam o resultado |
|---|---|
| Direto (sucesso/info/falha da ação) | **toast próprio E balão legado** (`OnDirectFeedback` chamava `ShowConfirmation(FromDirectFeedback(...))` **e** `ShowTrayNotification("CapParse", feedback.Message, icon)`) — a **mesma mensagem** nos dois canais, no mesmo canto → a duplicidade observada |
| Tradicional (com crop) | **apenas o toast próprio** (`ShowConfirmation(ForTraditionalCapture(true))`); o balão **nunca** é chamado nesse fluxo |
| Tradicional (cancelada) | nada (silêncio) |
| Falha da captura | `MessageBox` + registro no tooltip (`NoteConfirmation`); sem toast, sem balão |
| Primeira execução (modo escolhido) | balão legado (evento independente, não é resultado de captura) |

**Causa raiz 1 (duplicidade no Modo Direto):** `App.OnDirectFeedback` apresentava o resultado da **mesma operação** por dois canais — o toast próprio e o balão legado, com a mesma mensagem. Confirmação direta no código (duas chamadas, uma por canal); não há participação do Windows, da thread da UI ou do ciclo de vida WPF.

**Causa raiz 2 ("ausência" no Modo Tradicional): não há defeito no caminho da confirmação própria.** O fluxo tradicional já apresenta o toast próprio — o "overlay pequeno" que o usuário via **é** a confirmação própria, funcionando. O "overlay grande" que ele esperava é o balão legado, que por desenho não faz parte do fluxo tradicional (§72.4): não há chamada ausente, callback impedido ou estado bloqueando a apresentação. A expectativa de que o grande fosse a confirmação própria vem da **atribuição invertida** induzida pelo Modo Direto, onde os dois canais apareciam juntos.

## 73.3 Correção aplicada

- `App.OnDirectFeedback`: **removida** a chamada `ShowTrayNotification` (e o cálculo do ícone). O resultado de uma ação direta agora é apresentado **uma única vez**, pelo toast próprio. O feedback do runner, as mensagens (sucesso/info/falha) e a política de salvamento não mudaram.
- `ShowTrayNotification`/`ShowBalloonTip` **mantidos**: o único chamariz restante é o aviso da primeira execução ("Modo Direto ativado…") — evento independente, não resultado de captura (uso legítimo preservado, conforme o enunciado).
- Caminho do Modo Tradicional: **inalterado** (o toast já era o único e correto canal — "Captura pronta" alega apenas o crop, não o OCR nem arquivo).
- Comentários de documentação ajustados onde descreviam o balão como "sinal secundário" do resultado de operação (`App.xaml.cs` — campo `_toastWindow` e `OnDirectFeedback`; `CaptureConfirmation.cs`; `CaptureToastWindow.cs`; `DirectActionRunner.cs`). O comportamento do §72.4 ("mantém o `ShowTrayNotification` (balão secundário)") e o item 8 do §72.7 ficam **supervindos** por esta seção.
- Pipeline de captura/OCR, overlays, hotkeys, políticas de salvamento, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY`, `settings.json`: inalterados.

## 73.4 Testes

- **Novo** `tests/CapParse.Tests/ConfirmationChannelWiringTests.cs` (3 testes, nível de wiring, determinísticos — sem desktop, sem timers, sem posições de janela): o `App` não pode ser instanciado no processo de testes (§72.5), então a guarda lê a fonte da wiring e fixa o canal de cada caminho: (1) o resultado de uma ação direta passa pelo toast próprio e por **nenhum** segundo canal (`OnDirectFeedback` contém `ShowConfirmation(FromDirectFeedback(feedback))` e não contém `ShowTrayNotification`/`ShowBalloonTip`); (2) a captura tradicional concluída é confirmada pelo toast próprio (`ShowConfirmation(ForTraditionalCapture(true))` presente); (3) o balão segue presente no app (aviso de primeira execução) e ausente do caminho de resultado de operação.
- Cobertura existente mantida (decisões puras): `CaptureConfirmationTests` (policy tradicional/direta, cancelamento → silêncio, falha nunca é sucesso), `CaptureToastPresenterTests` (substituição no mesmo lugar, auto-hide, reuso da janela única), `CaptureToastWindowTests` (não rouba foco, não entra na taskbar, não recebe input), `DirectModeStatusTests` (tooltip = último resultado real), `DirectActionRunnerTests` (uma ação → no máximo um feedback real).
- A suíte foi de **591** para **594** testes (os 3 da guarda de wiring).

## 73.5 Evidências

- `dotnet build` (Debug): 0 erros, 1 aviso pré-existente (xUnit2020 em `OcrCollectionGeneratorTests.cs`) — nenhum aviso novo.
- `dotnet test` (Debug): **594/594 aprovados**, 0 falhas.
- `dotnet build -c Release`: 0 erros, 1 aviso pré-existente (o mesmo).
- `dotnet test -c Release`: **594/594 aprovados**, 0 falhas.
- `settings.json` não foi lido/escrito por esta correção; as alterações locais preexistentes (§§71.3–§72) foram preservadas; nenhum commit, tag ou push; `C:\Dev\CapParse` não foi tocado.
- **Não validado nesta sessão** (exige desktop real): o comportamento visual nos dois modos (exatamente um toast, ausência do balão no Modo Direto) — os testes automatizados não provam o comportamento de tela; ver §73.6.

## 73.6 Validação manual pendente (usuário, desktop real)

**Desfecho:** a validação subsequente do usuário (registrada em §77.1) confirmou que nenhum erro ou notificação duplicada aparece nos dois modos — a mudança visível esperada (um único toast) foi observada.

Passos mínimos:

1. **Modo Tradicional**: inicie uma captura (`Ctrl+Shift+X` ou "Capturar" da bandeja) e conclua a seleção. Deve aparecer **apenas um** toast: o cartão **pequeno, arredondado, com o tema do app** (glifo de check verde + "Captura pronta"), no canto inferior direito. **Não** deve aparecer o cartão **grande estilo notificação do Windows** (com o ícone do CapParse) — ele nunca fazia parte do fluxo tradicional.
2. **Modo Direto** (slot configurado): execute uma ação. Deve aparecer **apenas o mesmo toast pequeno** do app, com a mensagem real da ação ("Imagem copiada." / "Texto copiado." / "Imagem salva." etc.). O grande balão do Windows **não** deve mais aparecer — essa é a mudança visível em relação ao estado anterior.
3. **Cancelamento** (Esc na seleção): nenhum toast, nenhum balão.

Como distinguir os dois overlays (a atribuição inverte em relação ao reportado): a **confirmação própria do CapParse é o overlay PEQUENO** (cartão temático arredondado com glifo); o overlay GRANDE é o **balão legado do Windows** (cartão de notificação do shell com o ícone do app). Após a correção, ambos os modos exibem exatamente o pequeno; o grande desaparece do Modo Direto e nunca existia no Tradicional.


Itens já validados anteriormente e que devem permanecer: não roubar foco, auto-hide (~3 s), substituição em capturas consecutivas, tooltip da bandeja com o último resultado, encerramento sem janela órfã (reconferir no encerramento, se desejável).

## 73.7 Arquivos

- Alterados: `src/CapParse/App.xaml.cs` (`OnDirectFeedback` sem o balão; comentário do campo `_toastWindow`), `src/CapParse/UI/CaptureConfirmation.cs` (comentário), `src/CapParse/UI/CaptureToastWindow.cs` (comentário), `src/CapParse/UI/DirectActionRunner.cs` (comentários), `docs/development.md` (esta seção + §50 + nota de supervindo em §72.9).
- Novo: `tests/CapParse.Tests/ConfirmationChannelWiringTests.cs`.
- Não alterados: pipeline de captura/OCR, `FrozenOverlaySession`/overlays, hotkeys, `SettingsWindow`, `FirstRunWindow`, `DirectModeStatus.cs`, `settings.json`; nenhuma dependência adicionada.

---

# 74. Correção da cópia de texto do Modo Direto — fallback Win32 para o caminho OLE do clipboard (sessão atual, trabalho local)

Corrige o único defeito funcional residual após a validação da confirmação visual (§73): no Modo Direto, o atalho de **copiar texto** falhava com "Não foi possível copiar o texto. A área de transferência pode estar em uso por outro aplicativo.", e a falha persistia em novas tentativas (e também podia aparecer ao maximizar o CapParse). Os demais atalhos do Modo Direto (copiar imagem, salvar imagem) e todo o Modo Tradicional funcionavam. O trabalho anterior (§§64–§73) foi preservado integralmente. **Sem commit, tag ou push.**

**Supervindo (parcial):** o desenho de *caminho WPF primário + fallback Win32* descrito nesta seção foi substituído pelo **canal único Win32** do §76 (o `Win32TextClipboard` deixou de ser fallback e o `ITextClipboard`/`WpfTextClipboard` foram removidos como código morto); a análise do §74.2 sobre o caminho OLE do WPF permanece como história da investigação.

## 74.1 Evidência recolhida (trace do usuário + probe local)

**Trace do usuário** (`%TEMP%\capparse-trace-final.log`, sessões de 12:58–17:26): a exceção exata de TODAS as falhas de cópia de texto:

```text
System.Runtime.InteropServices.COMException (0x800401D0): Falha de OpenClipboard (0x800401D0 (CLIPBRD_E_CANT_OPEN))
   at System.Windows.Clipboard.CriticalSetDataObject(Object data, Boolean copy)
   at CapParse.UI.WpfTextClipboard.SetText(String text)
   at CapParse.UI.OcrTextCopier.TryCopyText(String text)
```

Padrão da sessão 16:01–16:07: capturas tradicionais ("Captura pronta") e cópias/salvamentos de imagem **bem-sucedidos** (16:06:25 "Imagem copiada."), enquanto as duas tentativas de copiar texto falharam (16:04:14, 16:04:25) — cada uma ~5 s após o fim da seleção, ou seja, exatamente quando o OCR termina e a escrita no clipboard ocorre.

**Probe local** (app WPF de descarte em `C:\Dev\clipprobe`, fora do repositório; processado no ambiente desta máquina):
- `OpenClipboard(0)` **cru** (Win32): 247/247 tentativas bem-sucedidas na thread da UI e 20/20 em thread de pool — o clipboard no nível Win32 funciona perfeitamente.
- `System.Windows.Clipboard.SetText` (caminho do WPF): falhas com `CLIPBRD_E_CANT_OPEN` **intermitentes** no mesmo processo/thread em que o cru funciona (2 de 3 execuções; quando falha, falha em todas as tentativas da execução).
- A sequência crua exata do `Win32TextClipboard` (`OpenClipboard` → `EmptyClipboard` → `GlobalAlloc` → `SetClipboardData(CF_UNICODETEXT)` → `CloseClipboard`) + leitura de volta: **OK + conteúdo MATCH** na mesma execução em que o caminho OLE estava indisponível.

## 74.2 Causa raiz (comprovada por código + WPF source + probe)

O caminho do WPF **não** é um `OpenClipboard` simples. Pela source do .NET 8 WPF (`PresentationCore/System/Windows/clipboard.cs` + `OleServicesContext.cs`): `Clipboard.SetText` → `CriticalSetDataObject` → `OleServicesContext.CurrentOleServicesContext.OleSetClipboard(...)`, onde `OleServicesContext` é um contexto **por thread** (slot `Thread.GetData`) que faz `OleInitialize` na thread de chamada e cuja falha de `OleSetClipboard` é o `CLIPBRD_E_CANT_OPEN` observado.

Conclusões:
1. **A falha é do caminho OLE do WPF, não do clipboard do Windows**: o mesmo processo abre o clipboard sem problema pela API crua (evidência 247/247), e a mensagem de exceção **não** contém "clipboard" — por isso a `ClipboardWritePolicy` (que só retenta falhas de lock com essa assinatura) **não** retentava, e retentar seria inócuo: não é lock de outro processo.
2. **Não há bug de thread no CapParse**: o caminho completo (`OnDirectFeedback` → `DirectActionRunner.RunAsync` → `RunRecognitionAsync` → `TryCopyText`) roda na thread da UI (STA) — callbacks da sessão de captura disparam apenas por eventos WPF (drag/Esc/Close) e todos os `await` do fluxo preservam o `SynchronizationContext` da UI.
3. **O gatilho é a quebra do estado OLE por thread após a criação/destruição de janelas na thread da UI**: no fluxo de copiar texto, as janelas de overlay são destruídas no fim da seleção, o OCR roda ~5 s em thread de pool, e a escrita no clipboard ocorre logo em seguida — com o estado OLE da thread instável (a falha também aparece ao maximizar a janela, que também altera o conjunto de janelas da thread). É uma fragilidade conhecida do caminho OLE do WPF, não um defeito do CapParse.
4. O copiar **imagem** usa o mesmo caminho OLE (`Clipboard.SetImage`) e também seria suscetível — apenas não foi observado falhando (janela de exposição menor: a escrita ocorre imediatamente após a seleção, sem o gap do OCR).

**Hipótese residual (não comprovada internamente):** o mecanismo exato dentro do OLE (associação de janela/mensagem do contexto por thread) não foi instrumentado — a evidência acima prova o componente falho (caminho OLE do WPF) e a independência do caminho cru, que é tudo o que a correção precisa.

## 74.3 Correção aplicada (menor alteração segura)

Novo canal de escrita **cru** para o texto, usado apenas como fallback do caminho WPF:

- **`src/CapParse/UI/Win32TextClipboard.cs`** (novo): `IRawTextClipboardWriter` + implementação Win32 (`OpenClipboard` com retentativas limitadas para lock de outro processo — erro 5/1418, mesmas formas da `ClipboardWritePolicy`; `EmptyClipboard`; `GlobalAlloc(GMEM_MOVEABLE)` + `GlobalLock`/`Marshal.Copy` UTF-16 com NUL final; `SetClipboardData(CF_UNICODETEXT)`). Propriedade de memória: no sucesso o clipboard assume a posse do bloco (nunca liberado); em qualquer falha o bloco é liberado e a exceção escapa. Nenhum conteúdo é logado.
- **`OcrTextCopier`**: construtor ganha `IRawTextClipboardWriter? rawFallback = null` (opcional — todos os call sites e testes existentes seguem sem fallback). Em `TryCopyText`, se o caminho WPF (após a política de retentativas) falhar **com exceção de classe clipboard** (`ExternalException`, que inclui o `COMException` do WPF) e houver fallback configurado, o texto é escrito pelo canal cru; sucesso real do fallback → resultado de sucesso (o texto está de fato no clipboard); fallback também falha → resultado de falha (nunca sucesso falso). Falhas **não** de clipboard (bug real) **nunca** vão para o fallback (não mascaram nada). A exceção primária original é sempre registrada no `CAPPARSE_TRACE` (agora com a thread), e a do fallback quando ocorre.
- **Wiring**: `App` (runner do Modo Direto) e `MainWindow` (botão de copiar texto do Modo Tradicional — mesmo caminho, mesma fragilidade) passam a injetar `new Win32TextClipboard()`. O construtor de testes da `MainWindow` ganha o parâmetro opcional (null nos testes → nenhum efeito no clipboard real do processo de teste).
- `ClipboardWritePolicy`, `WpfTextClipboard`, `CropImageCopier`/`WpfImageClipboard` (caminho de imagem), hotkeys, políticas de salvamento, confirmação visual (§73), `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY`: **inalterados**.

## 74.4 Testes (7 novos, determinísticos, sem clipboard real)

`tests/CapParse.Tests/OcrTextCopierRawFallbackTests.cs`:
1. Caminho WPF falha com a forma exata do defeito (`COMException` 0x800401D0 `CLIPBRD_E_CANT_OPEN`) → fallback cru escreve o mesmo texto → sucesso reportado.
2. WPF falha **e** o fallback falha → falha reportada com a mensagem de sempre, nunca sucesso falso.
3. WPF falha com lock de clipboard (`ExternalException` com a assinatura reconhecida) → também vai para o fallback.
4. WPF falha com exceção **não** de clipboard (`InvalidOperationException`) → fallback **não** é consultado (bug real não é mascarado).
5. WPF tem sucesso → fallback nunca é consultado (sem efeito colateral).
6. Sem fallback configurado (forma dos testes/versões anteriores) → comportamento anterior preservado.
7. `TryCopy` (ponto de entrada do botão da `MainWindow`) beneficia do mesmo fallback.

A implementação P/Invoke do `Win32TextClipboard` em si não é testável sem desktop (validação manual, §74.6); a lógica de decisão em torno dela é o que está fixado na suíte.

## 74.5 Evidências

- `dotnet build` (Debug): 0 erros, 1 aviso pré-existente (xUnit2020 em `OcrCollectionGeneratorTests.cs`) — nenhum aviso novo.
- `dotnet test` (Debug): **601/601 aprovados**, 0 falhas (594 da sessão §73 + 7 novos).
- `dotnet build -c Release`: 0 erros, 1 aviso pré-existente (o mesmo).
- `dotnet test -c Release`: **601/601 aprovados**, 0 falhas.
- Probe de descarte (`C:\Dev\clipprobe`, fora do repositório, removido ao final da sessão): validou a sequência crua exata do `Win32TextClipboard` (escrita + leitura de volta com MATCH) no ambiente em que o caminho OLE falhava.
- `settings.json` não foi lido/escrito; as alterações locais preexistentes (§§71.3–§73) foram preservadas; nenhum commit, tag ou push; `C:\Dev\CapParse` não foi tocado.
- **Não validado nesta sessão** (exige desktop real do usuário): o atalho real de copiar texto no Modo Direto — os testes automatizados não provam o comportamento no desktop.

## 74.6 Validação manual pendente (usuário, desktop real)

1. **Modo Direto — copiar texto** (o cenário do bug): configurar o slot de copiar texto, selecionar uma região **com texto** → o toast deve mostrar "Texto copiado." (e o texto deve colar corretamente em um editor). Repetir 2–3 vezes, incluindo uma captura imediatamente após a anterior: nunca mais o erro "área de transferência em uso".
2. **Modo Direto — região sem texto**: o toast informativo "Nenhum texto foi reconhecido nesta região." (comportamento preservado).
3. **Modo Direto — copiar imagem / salvar imagem**: continuam funcionando (sem regressão).
4. **Modo Tradicional**: botões "Copiar texto"/"Copiar imagem" da janela de resultado funcionam (mesmo fallback).
5. **Estabilidade**: após uma cópia de texto bem-sucedida, maximizar/restaurar a janela principal e copiar novamente — sem erro.
6. Se algum cenário falhar: reexecutar com `CAPPARSE_TRACE` ativo — o trace agora registra a thread e a exceção primária + a do fallback (`OcrTextCopier: ...`), o que discrimina definitivamente qualquer resíduo.

## 74.7 Arquivos

- Novos: `src/CapParse/UI/Win32TextClipboard.cs`, `tests/CapParse.Tests/OcrTextCopierRawFallbackTests.cs`.
- Alterados: `src/CapParse/UI/OcrTextCopier.cs` (fallback + diagnóstico com thread), `src/CapParse/App.xaml.cs` (wiring do runner do Modo Direto), `src/CapParse/MainWindow.xaml.cs` (parâmetro opcional do construtor + wiring), `docs/development.md` (esta seção + §50 + §50.2).
- Não alterados: `ClipboardWritePolicy`, `WpfTextClipboard`, `WpfImageClipboard`/`CropImageCopier`, `DirectActionRunner`, pipeline de captura/OCR, overlays, hotkeys, `settings.json`; nenhuma dependência adicionada.

## 74.8 Observação (fora do escopo)

O caminho de **copiar imagem** usa o mesmo caminho OLE do WPF (`Clipboard.SetImage`) e, em princípio, a mesma fragilidade (`CLIPBRD_E_CANT_OPEN`) — mas nenhum caso foi observado (a escrita ocorre imediatamente após a seleção, sem o gap do OCR). Um fallback DIB equivalente seria uma mudança significativamente maior (codificação `BitmapSource` → `CF_DIB`) e não há evidência de falha: **não implementado**; se o defeito aparecer no copiar imagem, reaproveitar o desenho desta sessão.

---

# 75. Modo Direto — cópia de texto: fallback tolerante a lock + instrumentação por estágio (sessão atual, trabalho local)

O usuário validou a correção do §74 no desktop e reportou o residual: no Modo Direto, o atalho de copiar texto **copia o texto** mas **continua exibindo a mensagem de erro de clipboard** ("Não foi possível copiar o texto. A área de transferência pode estar em uso por outro aplicativo."), com uma pequena engasgada/demora. O Modo Tradicional segue rápido, copia e mostra o "Captura pronta" normalmente. **Sem commit, tag ou push.**

**Incorporado:** o `OpenClipboard` com a janela da thread de chamada e a instrumentação por estágio descritos nesta seção fazem parte da implementação final do §76 (canal único); o enquadramento de "caminho WPF + fallback" desta seção é histórico.

## 75.1 Estado do repositório (inspecionado antes de agir)

- Branch `main`, HEAD `07fa7ea` (o mesmo do §74), com as alterações locais preexistentes (§§71.3–§74) preservadas integralmente: `Win32TextClipboard.cs`, os testes de fallback, o toast (`CaptureToast*`), o `App.xaml.cs` instrumentado.
- O único executável com Modo Direto na máquina é o Debug do `CapParseIntegI` (`bin\Debug\net8.0-windows\CapParse.exe`, build de 27/10 17:40 — **pós**-correção do §74). O repositório `C:\Dev\CapParse` (intocado, por regra) **não tem Modo Direto** em `src/`, então o atalho do usuário só pode ter sido executado pelo build corrigido.
- `settings.json` (`%LOCALAPPDATA%\CapParse\settings.json`) atualizado em 27/10 17:59 (durante a sessão de teste do usuário); estado final gravado: `DirectModeEnabled: false` (o usuário revertera o modo ao final dos testes). O arquivo não foi lido para escrita nem modificado.
- **Não existe trace pós-correção**: os logs `capparse-trace-*.log` mais recentes (`capparse-trace-final.log`, 17:27) são todos da era pré-fallback. A sequência exata das operações em que o usuário viu "copia + erro" nunca foi registrada — esta sessão adiciona a instrumentação que a captura.

## 75.2 Diagnóstico (por código + evidência disponível; o que restou a comprovar)

1. **Uma única operação no build corrigido não pode "copiar e dar erro de clipboard"**: se o fallback gravou o texto, `OcrTextCopier.TryCopyText` retorna `CopyOutcome(true, ...)` e o `DirectActionRunner` apresenta o feedback de sucesso ("Texto copiado."). O caminho de falha só produz a mensagem de clipboard quando **ambos** os canais falham. Logo, nas operações em que o usuário viu o erro, o fallback **também falhou** — e o "copia" observado vem das operações em que o clipboard estava livre (WPF ok, ou fallback ok).
2. **Defeito de código que faz o fallback falhar onde o caminho primário sobreviveria**: o `Win32TextClipboard` abria o clipboard com `OpenClipboard(IntPtr.Zero)`. Pela contrato Win32, com `hWnd` nulo a chamada **não espera** o lock de outro processo ser liberado (falha imediatamente com `ERROR_ACCESS_DENIED`), e o orçamento total do fallback era ~300 ms (3 tentativas × 150 ms) contra ~3 s do caminho WPF (3 tentativas × espera de lock de ~1 s). Um **lock transitório de outro processo** (gerenciador de clipboard, OneDrive, etc.) no desktop do usuário derruba o fallback em situações que o caminho primário toleraria — produzindo a **mesma mensagem** de antes da correção.
3. **A demora** decompõe em: OCR (~5 s no trace pré-correção — a confirmação do Modo Direto só aparece **após** o OCR; no Modo Tradicional o "Captura pronta" é mostrado no fim da seleção, **antes** do OCR, por isso "vai rápido") + na rota de falha, até ~3,6 s de esperas limitadas na thread da UI (retentativas WPF + retentativas do fallback).
4. **O que restava a comprovar** (exige o trace do usuário): se nas operações com erro o fallback falhou com `OpenClipboard failed (win32 error 5)` (lock de outro processo — a hipótese principal) ou com outro erro. A instrumentação do §75.4 captura exatamente isso.

## 75.3 Correção aplicada (menor alteração, baseada no contrato Win32)

- **`Win32TextClipboard`**: o `OpenClipboard` passa a usar uma **janela da thread de chamada** (resolvida com `EnumThreadWindows` na cada escrita; a thread da UI do aplicativo sempre possui pelo menos uma — a janela oculta de hotkey e a janela principal sobrevivem entre capturas), em vez de `IntPtr.Zero`. Com janela, a chamada **espera** o lock de outro processo ser liberado (limitado pelo timeout de lock do sistema, ~1 s) antes de falhar — a mesma tolerância do caminho WPF que o fallback está ali para apoiar; com 3 tentativas, o orçamento total passa a ~3,4 s, em paridade com o caminho primário. Sem janela na thread (caso de teste), mantém o comportamento anterior (`IntPtr.Zero`). O resolve é um método `internal static` (`ResolveCallingThreadWindow`) testável; nenhum wiring, construtor ou call site foi alterado.
- **Instrumentação (opt-in `CAPPARSE_TRACE`, sem conteúdo — só durações, tipos de exceção e tamanho do texto)**:
  - `OcrTextCopier.TryCopyText`: tempo de cada tentativa WPF (via novo hook `onAttemptFailed` opcional no `ClipboardWritePolicy.WriteWithRetry`), tempo total do caminho WPF, início/duração/resultado do fallback e o resultado final da cópia (sempre com a thread).
  - `Win32TextClipboard`: cada tentativa de `OpenClipboard` (janela usada, win32 erro implícito na exceção) e a gravação ok (chars, ms totais).
  - `DirectActionRunner` (CopyText): início da ação, duração do reconhecimento (failed/has-result/chars) e duração total com o resultado da cópia.
  - `App.RunRecognitionAsync`: início/fim do motor OCR com duração e chars.
  - `App.HandleDirectActionAsync`: entrada (ação, seleção, dpi) e tempo total até o fim da ação.
- `ClipboardWritePolicy` ganhou apenas o parâmetro opcional `onAttemptFailed` (null por padrão — os demais chamadores, inclusive o copiar imagem, são inalterados); `WpfTextClipboard`, `CropImageCopier`, hotkeys, políticas de salvamento, confirmação visual (§73), pipeline de captura/OCR: **inalterados**.

## 75.4 Testes (5 novos: 605 no total)

- `DirectActionRunnerTests` (2): (a) caminho WPF falha com a forma exata do defeito (`COMException` 0x800401D0) e o fallback grava → o feedback do runner é **Success "Texto copiado."** (nunca o erro de clipboard — o cenário exato reportado), com **uma única** escrita do fallback; (b) ambos os canais falham → o feedback é **Error** com a mensagem de sempre (o feedback espelha o resultado real, sem sucesso falso).
- `OcrTextCopierRawFallbackTests` (3): (a) fallback bem-sucedido grava **uma** vez (sem segunda escrita); (b) a entrada por estado (`TryCopy`, o botão da `MainWindow`) reporta o mesmo sucesso do fallback; (c) thread sem janelas → `ResolveCallingThreadWindow()` retorna `IntPtr.Zero` (comportamento NULL preservado; roda em thread dedicada para não depender de janelas de outras suítes).
- Coberturas já existentes que permanecem e fixam os itens da lista de regressão: WPF ok → fallback nunca consultado; exceção não-clipboard → fallback nunca consultado; ambos falham → falha; texto vazio → não copia; cópia de imagem e Modo Tradicional intactos.
- O P/Invoke do `Win32TextClipboard` (incluindo o `OpenClipboard` com janela) continua sem teste automatizado — exige desktop (validação manual, §75.6).

## 75.5 Evidências

- `dotnet build` (Debug): 0 erros, 1 aviso pré-existente (xUnit2020 em `OcrCollectionGeneratorTests.cs`).
- `dotnet test` (Debug): **605/605 aprovados**, 0 falhas, 0 ignorados.
- `dotnet build -c Release`: 0 erros, 1 aviso pré-existente (o mesmo).
- `dotnet test -c Release`: **605/605 aprovados**, 0 falhas, 0 ignorados.
- Um dos novos testes capturou um erro real de P/Invoke durante o desenvolvimento (`GetCurrentThreadId` declarado contra `user32.dll` em vez de `kernel32.dll` — o host de teste morreu com `EntryPointNotFoundException`); corrigido e a suíte passa limpa.
- `settings.json` não foi lido para escrita nem modificado; as alterações locais preexistentes (§§71.3–§74) preservadas; nenhum commit, tag ou push; `C:\Dev\CapParse` não foi tocado.
- **Não validado nesta sessão** (exige desktop real do usuário): o atalho real de copiar texto no Modo Direto — em particular, se nas operações com erro o fallback agora sobrevive a um lock de outro processo, ou se outro mecanismo (ainda não identificado) produz o erro residual.

## 75.6 Validação manual pendente (usuário, desktop real)

1. Iniciar o CapParse **com a variável `CAPPARSE_TRACE` apontando para um arquivo** (ex.: `set CAPPARSE_TRACE=%TEMP%\capparse-trace-75.log` no shell que inicia o `CapParse.exe` de Debug do `CapParseIntegI`).
2. Ativar o Modo Direto (Configurações) com o atalho de copiar texto configurado.
3. Usar o atalho de copiar texto com uma região **com texto**; colar no Bloco de Notas. Repetir 2–3 vezes, incluindo capturas consecutivas.
4. Maximizar/restaurar a janela principal e repetir a ação.
5. Confirmar: texto colado, **sem** o erro de clipboard, toast "Texto copiado." (e o "Captura pronta" do Modo Tradicional intacto).
6. **Se qualquer operação der o erro de clipboard**: enviar o arquivo de trace — as novas linhas (`OcrTextCopier: WPF attempt N failed after X ms (HRESULT ...)`, `Win32TextClipboard: open ok on attempt N (window ...)` ou a exceção `OpenClipboard failed (win32 error ...)`, `DirectActionRunner: CopyText finished after X ms (ocr Y ms, ...)`) discriminam definitivamente a causa residual: lock de outro processo (hipótese principal), quebra OLE persistente ou outra.

## 75.7 Arquivos

- Alterados: `src/CapParse/UI/Win32TextClipboard.cs` (open com janela da thread + trace), `src/CapParse/UI/OcrTextCopier.cs` (instrumentação por estágio), `src/CapParse/UI/ClipboardWritePolicy.cs` (hook opcional `onAttemptFailed`), `src/CapParse/UI/DirectActionRunner.cs` (trace das etapas do CopyText), `src/CapParse/App.xaml.cs` (trace do OCR e da ação direta), `tests/CapParse.Tests/DirectActionRunnerTests.cs` (2 testes + fakes), `tests/CapParse.Tests/OcrTextCopierRawFallbackTests.cs` (3 testes), `docs/development.md` (esta seção).
- Não alterados: `WpfTextClipboard`, `CropImageCopier`/`WpfImageClipboard`, `CaptureToast*`/`CaptureConfirmation*`, pipeline de captura/OCR, `FrozenOverlaySession`/overlays, hotkeys, `SettingsWindow`/`FirstRunWindow`, `settings.json`; nenhuma dependência adicionada.

---

# 76. Modo Direto — cópia de texto: canal único Win32 + fim do stall multi-segundo (sessão atual, trabalho local)

Diagnóstico definitivo do clipboard no Direct Mode, a partir do trace `capparse-trace-75.log` (operação de 28/10, 09:38). O defeito: o atalho de copiar texto demora ~4,6 s (OCR ~0,94 s + clipboard ~3,61 s) e termina com a notificação "Não foi possível copiar o texto. A área de transferência pode estar em uso por outro aplicativo." **Sem commit, tag ou push.**

## 76.1 Evidência recolhida (trace do usuário + source WPF verificada)

**Trace `capparse-trace-75.log`** (sessão 09:37:03–09:40:09):

```text
09:37:03.287 App: CAPPARSE_TRACE active                      (início do processo)
09:38:05.356 HandleDirectActionAsync: action CopyText started
09:38:06.282 RunRecognitionAsync: engine finished after 922 ms
09:38:07.295 OcrTextCopier: WPF attempt 1 failed after 1000 ms: COMException (800401D0)
09:38:08.429 OcrTextCopier: WPF attempt 2 failed after 1141 ms: COMException (800401D0)
09:38:09.563 OcrTextCopier: WPF attempt 3 failed after 1141 ms: COMException (800401D0)
09:38:09.563 OcrTextCopier: WPF path failed, starting the raw Win32 fallback
09:38:09.891 OcrTextCopier: raw Win32 fallback failed after 328 ms:
             ExternalException (OpenClipboard failed (win32 error 5).)
09:38:09.892 OcrTextCopier: copy failed after 3610 ms
```

Fatos extraídos:

1. **A cópia falha foi a PRIMEIRA e única operação de clipboard do processo** (início às 09:37:03, nenhuma escrita de clipboard anterior no trace): o CapParse não era dono do clipboard e não deixou nenhum lock aberto — descarta-se a auto-incriminação.
2. **Cada "tentativa WPF" durou ~1,0–1,14 s por causa do loop de retry interno do próprio WPF .NET 8** (source verificada nesta sessão: `dotnet/wpf`, branch `release/8.0`, `PresentationCore/System/Windows/clipboard.cs`, `CriticalSetDataObject`: `while(true)` com `OleRetryCount = 10` tentativas de `OleSetClipboard` e `Thread.Sleep(OleRetryDelay = 100)` **na thread de chamada**, "as mitigation for clipboard locking issues in TS sessions"). A política externa do app empilhou 3 dessas chamadas: ~3,3 s de `Thread.Sleep` na thread da UI + 328 ms do fallback = os 3,6 s do trace.
3. **O fallback Win32 COM JANELA (`EnumThreadWindows`) falhou com erro 5 em dezenas de ms por tentativa** (328 ms totais para 3 tentativas incluindo 2×150 ms de sleep). Pelo contrato do `OpenClipboard`, com handle de janela a chamada **espera** o lock de outro processo ser liberado (limitado pelo `InhibitTimeout`, ~1000 ms por padrão) antes de falhar. Falhar em muito menos que esse tempo significa que o dono do lock **não era um processo vivo e responsivo**.
4. **Dois mecanismos independentes (OLE do WPF e Win32 puro, na mesma thread) falharam em abrir o clipboard** → o lock estava **no nível Win32**, não no estado OLE por-thread. Isso **contradiz** a hipótese de causa-raiz do §74.2 ("quebra do estado OLE por thread") como explicação completa: o §74.1 tinha mostrado o cru funcionando 247/247 na máquina de teste, mas neste trace o cru também falhou.
5. O usuário reporta que as demais ações do Direct Mode (copiar imagem — mesmo caminho OLE) e o Modo Tradicional funcionam normalmente → o lock é **transitório entre operações**; o clipboard é abri-vel na maioria dos momentos.

## 76.2 Causa (o que ficou demonstrado × o que resta hipótese)

**Demonstrado:**
- Os vários segundos de espera são **autoinfligidos pelo app**: 3× o loop interno de ~1 s do WPF (polling ineficaz contra um lock que falha rápido) + retentativas do fallback. Nenhum retry curto resolve um lock com assinatura de falha rápida; a única tolerância útil é a espera nativa do `OpenClipboard` com janela (`InhibitTimeout`) contra um locker **vivo**.
- O lock no momento da falha era de nível Win32 (ambos os canais falharam) e seu dono não era um processo vivo e responsivo (assinatura de falha rápida do open com janela).
- O app não é o locker (primeira operação do processo; nenhuma outra thread abre o clipboard).

**Hipóteses (não confirmadas — exigem o próximo trace ou o experimento do §76.6):**
- H1: lock de um **processo vivo externo** (no Windows 11, o broker do histórico de clipboard é o candidato mais provável; gerenciadores de clipboard e OneDrive também podem) — a API pública `GetOpenClipboard()` nomeia o processo dono de um lock **vivo** (PID); o trace agora a registra em cada tentativa de open falha.
- H2: **cadeia de viewers quebrada / dono morto** (processo que morreu com o clipboard aberto, sem repassar a cadeia): nenhum PID vivo existe para o sistema esperar — `GetOpenClipboard()` retorna 0 com o open falhando. Nenhuma API pública identifica um dono morto; nem o app nem o OS expõem o dono do lock nesses casos.

**Limitação declarada:** não é possível, pelas APIs públicas disponíveis, identificar o processo responsável quando o dono é morto (H2) — apenas quando é vivo (H1, via `GetOpenClipboard`).

## 76.3 Correção aplicada

**Canal único de escrita de texto** (fim da alternância entre mecanismos sem justificativa): o `Win32TextClipboard` (Win32 puro, `CF_UNICODETEXT` — exatamente os dados que o caminho WPF colocaria no clipboard) passa a ser o **único** canal de texto, usado pelo `OcrTextCopier` nos dois modos (Direct e Tradicional). O caminho WPF (OLE) é removido como writer de texto (`ITextClipboard`/`WpfTextClipboard` excluídos — código morto): o loop interno de 10×100 ms dele, somado a qualquer política externa, é a origem do stall, e a tolerância que ele dava (polling ~1 s) é reproduzida pela espera nativa do `OpenClipboard` com janela em **uma** chamada.

**Política de open baseada em evidência** (`Win32TextClipboard`, função pura `ShouldRetryOpen` testável):
- Apenas erros transitórios são retentados: `ERROR_ACCESS_DENIED` (5) e `ERROR_NO_CLIPBOARD` (1418); qualquer outro erro falha na hora.
- **Discriminação por tempo de falha**: um open COM janela que falha em ≥100 ms (≥ o limite `FastFailLimitMilliseconds`, muito abaixo do `InhibitTimeout` de ~1000 ms) significa que o sistema **esperou** um dono vivo e ele seguiu segurando o lock → vale retentar (delay 150 ms, máx. 3 tentativas). Falha em <100 ms = dono não-responsivo (dono morto / cadeia quebrada) → **para imediatamente**: nenhuma retentativa limpa esse lock (a assinatura exata do trace-75, que antes custava 3,6 s e agora custa dezenas de ms).
- O open usa a janela da thread de chamada (`EnumThreadWindows`; a UI thread sempre possui a janela oculta de hotkey e a principal); sem janela, `IntPtr.Zero` (comportamento anterior, só em threads sem janelas, como em testes).
- Instrumentação opt-in (`CAPPARSE_TRACE`) por tentativa de open falha: janela usada, win32 error, **tempo do open** e **PID do locker vivo via `GetOpenClipboard()`** (0 = assinatura de dono não-responsivo) — o próximo trace aponta o processo responsável quando as APIs permitem.

**Comportamento resultante (thread da UI):**
- Clipboard livre: escrita em alguns ms (caminho comum — sem nenhuma espera).
- Lock de dono vivo que libera em <~1 s: a **primeira** tentativa nativa espera e completa (≤ ~1 s, o melhor caso que o WPF já tinha).
- Lock persistente de dono vivo: até 3×(~1 s de espera nativa + 150 ms) — o mesmo orçamento que o caminho WPF tinha, e só nesse cenário patológico.
- Dono não-responsivo (o caso do trace-75): **falha em dezenas de ms** com a mensagem de sempre (antes: 3,6 s).

**Sem efeito colateral**: `ClipboardWritePolicy` (caminho de **imagem**, que funciona) intacto; captura, OCR, toasts, hotkeys, configurações, `CAPPARSE_TRACE`/`CAPPARSE_NO_OVERLAY` e `settings.json` inalterados.

## 76.4 Testes (suíte reescrita no contrato de canal único: 607 no total)

- `OcrTextCopierTests` (reescrito): sucesso, vazio (não toca o clipboard), falha de clipboard → resultado de falha, lock transitório limpo **dentro** da chamada do writer → sucesso com **exatamente 1** invocação do writer (o copier nunca empilha retry externo), lock persistente → mensagem de sempre em 1 chamada, exceção não-clipboard → resultado de falha (nunca lançada).
- `OcrTextCopierWriterTests` (novo, substitui `OcrTextCopierRawFallbackTests`): contrato do writer (sucesso real → sucesso; lock → falha sem sucesso falso; bug → não mascarado; entrada por estado), `ResolveCallingThreadWindow` em thread sem janelas → `IntPtr.Zero`, e a decisão pura `ShouldRetryOpen`: erro transitório + falha lenta + orçamento → retenta; **falha rápida (assinatura do trace-75) → não retenta**; orçamento esgotado → não retenta; erro 1418 lento → retenta; erro não-transitório → não retenta; fronteira em 100 ms → retenta.
- `DirectActionRunnerTests` (2 testes atualizados + fakes): writer recupera um lock transitório → feedback **Success "Texto copiado."** com 1 invocação; writer falha → feedback **Error** com a mensagem de sempre (sem sucesso falso).
- `OcrTextCopierHistoryTests` (fakes atualizados para o writer).
- `ClipboardWritePolicyTests` e `CropImageCopierTests` (caminho de imagem): **inalterados**.
- O P/Invoke do `Win32TextClipboard` (open com janela, `GetOpenClipboard`) continua sem teste automatizado — exige desktop (validação manual, §76.6).

## 76.5 Evidências

- `dotnet build` (Debug): 0 erros, 1 aviso pré-existente (xUnit2020 em `OcrCollectionGeneratorTests.cs`) — nenhum aviso novo.
- `dotnet test` (Debug): **607/607 aprovados**, 0 falhas, 0 ignorados.
- `dotnet build -c Release`: 0 erros, 1 aviso pré-existente (o mesmo).
- `dotnet test -c Release`: **607/607 aprovados**, 0 falhas, 0 ignorados.
- Source WPF .NET 8 verificada nesta sessão (`dotnet/wpf` branch `release/8.0`, `clipboard.cs`): `CriticalSetDataObject` com `OleRetryCount = 10` / `OleRetryDelay = 100 ms` / `Thread.Sleep` na thread de chamada — confirma o mecanismo do stall de ~1 s por tentativa.
- `settings.json` não foi lido para escrita nem modificado; as alterações locais preexistentes (§§71.3–§75) preservadas (diff verificado); nenhum commit, tag ou push; `C:\Dev\CapParse` não foi tocado.
- **Não validado nesta sessão** (exige desktop real do usuário): o atalho real de copiar texto no Modo Direto — em particular, se o lock do cenário de falha agora é reportado em dezenas de ms (e não 3,6 s) e se `GetOpenClipboard()` nomeia o processo responsável (H1) ou retorna 0 (H2).

## 76.6 Validação manual pendente (usuário, desktop real)

**Desfecho:** os itens 1–5 foram validados com sucesso pelo usuário no desktop (registro em §77.1: cinco cópias consecutivas de texto no Modo Direto OK, Modo Tradicional OK, copiar/salvar imagem OK, cópias após alternar ações OK, nenhum erro ou notificação duplicada). Os itens 6–7 se aplicam apenas em caso de novo defeito.

1. Iniciar o CapParse **com a variável `CAPPARSE_TRACE` apontando para um arquivo** (ex.: `set CAPPARSE_TRACE=%TEMP%\capparse-trace-76.log` no shell que inicia o `CapParse.exe` de Debug do `CapParseIntegI`).
2. Ativar o Modo Direto (Configurações) com o atalho de copiar texto configurado.
3. Usar o atalho de copiar texto com uma região **com texto**; colar no Bloco de Notas. **Repetir 5+ vezes consecutivas**, incluindo capturas em sequência (a repro do defeito).
4. **Modo Tradicional**: capturar e usar "Copiar texto" da janela de resultado (regressão — mesmo canal).
5. **Outras ações do Direct Mode**: copiar imagem / salvar imagem (regressão — caminho de imagem intacto).
6. **Experimento A/B (só se o erro de clipboard voltar)**: desativar o histórico de clipboard do Windows 11 (Configurações → Sistema → Área de transferência → "Histórico da área de transferência" desligado), reiniciar o app no shell com `CAPPARSE_TRACE` e repetir o item 3. Se as falhas desaparecerem, o broker do histórico é o locker (H1 confirmada); se persistirem, o trace discrimina o resto.
7. **Leitura do trace em caso de falha**: as linhas `Win32TextClipboard: open attempt N failed in X ms (window ..., win32 error E, clipboard open by pid P)` discriminam os três cenários:
   - `X` grande (~1000 ms) + `P` ≠ 0 → lock de processo **vivo** → `P` é o PID do responsável (H1; nomear o processo pelo PID).
   - `X` pequeno (<100 ms) + `P` = 0 → **dono não-responsivo** (dono morto / cadeia de viewers quebrada) (H2) — não identificável por APIs públicas.
   - `X` pequeno + `P` ≠ 0 → locker vivo que o sistema não esperou (ex.: `InhibitTimeout` alterado por `HKEY_CURRENT_USER\Clipboard\InhibitTimeout`) — verificar o valor do registro.
8. O sucesso do toast "Texto copiado." agora implica **escrita real confirmada** (`SetClipboardData` + `CloseClipboard` concluídos) — nunca há sucesso sem escrita, e a falha agora ocorre em dezenas de ms no cenário do trace-75, sem o stall de 3,6 s.

## 76.7 Arquivos

- Alterados: `src/CapParse/UI/Win32TextClipboard.cs` (política de open com discriminação por tempo de falha + `GetOpenClipboard` no trace + `ShouldRetryOpen` puro; classe promovida de fallback a canal único), `src/CapParse/UI/OcrTextCopier.cs` (writer único, sem retry externo; docs), `src/CapParse/App.xaml.cs` (wiring: `new OcrTextCopier(new Win32TextClipboard())`), `src/CapParse/MainWindow.xaml.cs` (construtor: `IRawTextClipboardWriter` no lugar de `ITextClipboard` + fallback), `tests/CapParse.Tests/OcrTextCopierTests.cs` (reescrito), `tests/CapParse.Tests/OcrTextCopierHistoryTests.cs` (fakes), `tests/CapParse.Tests/DirectActionRunnerTests.cs` (2 testes + fakes), `docs/development.md` (esta seção).
- Removidos: `src/CapParse/UI/ITextClipboard.cs` (`ITextClipboard` + `WpfTextClipboard` — código morto após a promoção do writer Win32 a canal único), `tests/CapParse.Tests/OcrTextCopierRawFallbackTests.cs` (substituído por `OcrTextCopierWriterTests.cs`).
- Novos: `tests/CapParse.Tests/OcrTextCopierWriterTests.cs`.
- Não alterados: `ClipboardWritePolicy` (+testes), `CropImageCopier`/`WpfImageClipboard` (caminho de imagem), `DirectActionRunner`, `CaptureToast*`/`CaptureConfirmation*`, pipeline de captura/OCR, `FrozenOverlaySession`/overlays, hotkeys, `SettingsWindow`/`FirstRunWindow`, `DirectModeStatus`, `settings.json`; nenhuma dependência adicionada.

---

# 77. Consolidação das Etapas 1/2 — commits locais, validação final do clipboard e estado documental (trabalho local)

## 77.1 Validação manual final do usuário (fecha os itens pendentes do §76.6)

O usuário validou o canal único Win32 de texto no desktop real:

| Cenário | Resultado |
|---|---|
| Cinco cópias consecutivas de texto no Modo Direto | OK — texto colado, sem o erro de clipboard |
| Modo Tradicional (copiar texto na janela de resultado) | OK |
| Copiar imagem / salvar imagem no Modo Direto | OK (sem regressão) |
| Cópias após alternar ações | OK |
| Erros ou notificações duplicadas | nenhum observado |

Com isso, os itens 1–5 do §76.6 foram validados com sucesso no desktop do usuário. O experimento A/B (item 6) e a leitura discriminativa do trace (item 7) só se aplicam **se** o erro de clipboard voltar. As hipóteses H1/H2 do §76.2 permanecem como explicação do lock transitório de terceiros observado no trace-75: o comportamento resultante (falha rápida em dezenas de ms, sem stall multi-segundo) é o projetado para esse cenário, e o desktop do usuário não reportou novas falhas. A investigação do fechamento precoce do balão legado (§71.3, H1–H3) permanece **aberta**, mas o balão deixou de ser o canal de confirmação crítica (§73) — ele fica apenas no aviso de primeira execução.

## 77.2 Etapa 1 — commit funcional `632c671`

`feat: add capture confirmation toast, tray tooltip and Win32 text clipboard` — 24 arquivos (implementação + testes): o toast próprio (`CaptureConfirmation`/`CaptureToastPresenter`/`CaptureToastWindow`), o tooltip da bandeja com o último resultado (`DirectModeStatus.TrayTooltip`), o canal único de texto `Win32TextClipboard` (`IRawTextClipboardWriter`; remoção de `ITextClipboard`/`WpfTextClipboard`), a instrumentação opt-in `CAPPARSE_TRACE` (janela de broadcast oculta, ciclo de vida do ícone, estágios de OCR/cópia, fallback do log de trace) e o cartão de confirmação do Modo Direto na primeira execução. `CAPPARSE_NO_OVERLAY` preservado. Validação executada: `dotnet test` **607/607 aprovados** em Debug e Release. `settings.json` e o repositório auxiliar `C:\Dev\CapParse` intocados.

## 77.3 Etapa 2 — commit de documentação

Este commit registra a consolidação documental alinhada ao estado commitado: `README.md` (Modo Direto, escolha na primeira execução, toast, tooltip da bandeja, variáveis de diagnóstico, pacote publicado × branch `main`), `docs/development.md` (§50/§50.2 + esta seção), `docs/product.md` (§14), `docs/ui.md` (tooltip da bandeja, feedback, primeira execução) e `docs/architecture.md` (canal de clipboard, fluxo, bandeja). Sem alterações de código ou configuração.

## 77.4 Estado e pendências

- `main` local: `07fa7ea` + `632c671` + este commit de documentação — **3 commits à frente de `origin/main`** (`e225eb6`); working tree limpo. **Push e nova release pendentes** (fora do escopo das Etapas 1–2; a próxima release será a primeira a incluir o Modo Direto e o canal de confirmação em um pacote distribuído). *Atualização posterior: o push foi concluído em 2026-10-28 (HEAD = `origin/main` = `df87fdf`) e a release que inclui esse trabalho foi preparada como `v0.1.0-beta.4` em §78.*
- Pendentes de validação natural: o próximo trace com a instrumentação de §71.3.2/§75/§76 (apenas se um balão/defeito ocorrer) e o caminho de copiar imagem (§74.8 — mesma fragilidade OLE em princípio, sem evidência de falha).

---

# 78. Preparação da v0.1.0-beta.4 (sessão atual)

Sessão de preparação da quarta candidata beta, a partir do HEAD publicado `df87fdf` (= `origin/main`; working tree limpo ao iniciar). Autorizada explicitamente pelo usuário: preparar o pacote e a documentação, **sem** criar tag, sem push adicional e sem publicar a GitHub Release nesta etapa — a publicação fica pendente da aprovação explícita do usuário sobre o resultado final.

## 78.1 Escopo executado

- **Bump de versão**: `<Version>` `0.1.0-beta.3`→`0.1.0-beta.4` em `src/CapParse/CapParse.csproj` (fonte única de verdade do nome do pacote, lida por `build/publish-win-x64.ps1`; `AssemblyVersion`/`FileVersion` numéricas inalteradas, como exige o Windows).
- **Pacote de distribuição**: gerado pelo script oficial `build/publish-win-x64.ps1` (Restore → build Release → testes Release → publish win-x64 self-contained single-file → remoção dos 3 modelos v5 não utilizados pelo preset PP-OCRv6 Small → inspeção → ZIP + SHA-256). O script não altera arquivos versionados (a saída vai para `build/dist/`, ignorado pelo `.gitignore`).
- **Documentação**: `README.md` (badge, links de release/ZIP, SHA-256 e remoção das ressalvas "branch `main` / próxima release" — o Modo Direto, o toast e o tooltip da bandeja passam a estar no pacote publicado) e `docs/development.md` (§50/§50.2/§50.5/§50.6/§50.9 + nota em §77.4 + esta seção).
- **Executado nesta etapa**: commit local de preparação (csproj + README + docs, mensagem `chore: prepare beta.4 release`), sem push. **Não executado (pende aprovação/publicação do usuário)**: tag anotada `v0.1.0-beta.4`, push e GitHub Release + upload do asset.

## 78.2 Conteúdo do pacote (novo desde a beta.3)

Tudo o que está em `main` após `8540f8c` (tag da beta.3) e em nenhum pacote anterior — não há trabalho em branch separada; a `main` é a fonte do pacote:

- **Modo Direto**: atalhos globais por ação (copiar imagem, OCR + copiar texto, salvar imagem, com políticas de salvamento Manual/Automático), escolha do modo na primeira execução e ativação/persistência nas Configurações (`07fa7ea` + estágios corretivos §64–§70);
- **Confirmação visual própria (toast)** do resultado das capturas/ações nos dois modos; o balão legado fica apenas no aviso de primeira execução (§72/§73);
- **Tooltip do ícone da bandeja** com o último resultado confirmado (lembrete de atalhos quando o Modo Direto está ativo sem atalhos);
- **Canal único de texto `Win32TextClipboard`** — corrige a falha `CLIPBRD_E_CANT_OPEN` e o stall multi-segundo do caminho OLE do WPF na cópia de texto do Modo Direto (validação final do usuário em §77.1);
- Instrumentação de diagnóstico opt-in `CAPPARSE_TRACE` (preservada; `CAPPARSE_NO_OVERLAY` também preservado);
- Documentação atualizada (README bilíngue, product/ui/architecture/development).

## 78.3 Evidências

- Build **Release** (via script oficial): 0 erros; 1 aviso — o preexistente xUnit2020 em `OcrCollectionGeneratorTests.cs`; nenhum aviso novo.
- Testes **Release**: **607/607 aprovados** (suíte completa, incluindo os smoke tests de OCR com o modelo real).
- Build + testes complementares em **Debug**: 0 erros, **607/607 aprovados**; mesmo aviso preexistente.
- Pacote: `build/dist/CapParse-v0.1.0-beta.4-win-x64.zip` — **104.755.029 bytes (99,9 MB)**; SHA-256 `727028263DF57648C246362D7A55ECDB9426843E2640CB99C18A1DB7F2D771D1` (recalculado independentemente com `certutil`, idêntico ao do script).
- Conteúdo do ZIP (inspecionado e extraído com sucesso em pasta temporária): exatamente os 5 arquivos esperados — `CapParse.exe` (191.845.526 bytes, single-file self-contained com runtime .NET e nativas embutidas) + `models/v5/ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx`, `models/v6/PP-OCRv6_det_small.onnx`, `models/v6/PP-OCRv6_rec_small.onnx`, `models/v6/ppocrv6_dict.txt`. Sem PDB, sem artefatos de desenvolvimento, sem segredos.
- Executável publicado: `ProductVersion` embutida `0.1.0-beta.4+df87fdf8430d29b32cf90783f52ae5054f4420e5` (versão correta no commit publicado); `FileVersion` `0.1.0.0` (numérica, por design).
- Teste em diretório limpo (agente): ZIP extraído para `C:\tmp\capparse-beta4-xw17`; `CapParse.exe` inicializou, permaneceu estável por ~15 s (WorkingSet ~138,9 MB) sem depender do ambiente de desenvolvimento e foi encerrado limpo; a pasta temporária foi removida. Cobertura: inicialização — o OCR a partir do pacote embalado só pode ser validado interativamente (mesma limitação da M15).
- Artefatos históricos preservados: `CapParse-v0.1.0-beta.1/2/3-win-x64.zip` em `build/dist` intactos (o script só substitui o ZIP com o mesmo nome — inexistente para beta.4).
- Tags preexistentes `v0.1.0-beta.1/2/3` inalteradas; **nenhuma tag nova criada**; nenhum push nesta sessão.

## 78.4 Pendências (dependem de aprovação/publicação do usuário)

- Revisão e commit do preparo (csproj + README + docs) — **concluído**: commit local `chore: prepare beta.4 release` (sem push).
- Tag anotada `v0.1.0-beta.4` + push.
- GitHub Release `v0.1.0-beta.4` + upload manual de `build/dist/CapParse-v0.1.0-beta.4-win-x64.zip` (padrão da beta.3, feita pelo usuário; as notas da release ficam a cargo do usuário — padrão da beta.3, cujo corpo estava vazio).
- O README registra a `v0.1.0-beta.4` como preparada e aguardando publicação (a última release publicada continua sendo a `v0.1.0-beta.3`), com o nome do pacote e o SHA-256 documentados; os links de release/asset da beta.4 só passam a existir após a publicação pelo usuário.

---

# 79. R2 (hotkey) e R3 (proteção das configurações)

Trabalho posterior à beta.4, **publicado em `origin/main` em 2026-12-01** (ainda não incluído em nenhum pacote/release).

## 79.1 R2 — `54e49e1` (publicado)

`GlobalHotkey.OnWindowMessage` passou a verificar `WM_HOTKEY` antes de converter `wParam`: outras mensagens carregam valores que não cabem em `Int32`. Teste de regressão em `GlobalHotkeyStaleMessageTests`; validação manual concluída pelo usuário.

## 79.2 R3 — persistência redesenhada, `7e456b4` (publicado)

Commit `feat: protect settings persistence and shortcut recording` — inclui também a correção do R8 e o perfil isolado de Debug (§79.3).

- **Histórico**: a leitura devolvia os padrões sem distinguir arquivo ausente de ilegível, e a primeira execução gravava por cima. Uma primeira correção (Missão 05) foi revista criticamente e tinha seis defeitos (D1–D6) e dois anteriores (P1–P2); a Missão 06 a substituiu. Garantias, limites e recuperação estão em `architecture.md`; o comportamento das janelas, em `ui.md`.
- **D1** edição sem perda do documento, estado `Degraded` por campo, texto decodificado estritamente. **D2** trava entre instâncias e comparação do conteúdo imediatamente antes do rename. **D3** backup escrito com nome temporário, relido e só então renomeado. **D4** temporário exclusivo, forçado ao disco, limpo na gravação seguinte. **D5** a primeira execução informa o resultado. **D6** avisos de carga e de gravação independentes. **P1** toda recusa mantém a edição. **P2** o Modo Direto só é anunciado quando está ativo. **P3** (edição obsoleta entre janelas) resolvido pela fusão.
- **Decisões**: salvar explicitamente substitui os valores não reconhecidos (com backup); propriedades desconhecidas são mantidas; `Version` continua 1, sem migração; falha só de escrita continua aplicando para a sessão, e as demais recusam antes de ativar; a rejeição de atalhos deixou de ser modal; os atalhos gravados não repetem mais `IsValid`/`DisplayString` (derivados da combinação e não usados na leitura).
- **Um novo campo** entra em `AppSettings` e em `SettingsDocument.Fields`; um teste por reflexão falha se faltar.
- **Testes**: `SettingsDocumentTests`, `SettingsStoreTests` (inclui derrubar cada operação de arquivo, uma a uma, como falha e como interrupção, e instâncias concorrentes), `SettingsSessionTests`, `SettingsWindowSaveTests`. Só diretórios temporários; nenhum teste abre o `settings.json` real.
- **Pendente**: duas sessões independentes do Windows (duas instâncias na mesma sessão não equivalem a isso); queda de energia não é testável aqui.

## 79.3 Validação integrada (Missão 07; publicada com o R3)

- **Perfil isolado (somente Debug)**: um arquivo `CapParse.isolated` ao lado do executável, com o caminho completo de uma pasta que contenha `CapParse.isolated-profile`, faz aquela cópia usar apenas essa pasta (`Configuration/SettingsLocation`). Um marcador que não pode ser honrado impede a abertura, em vez de cair no arquivo do usuário; a ausência do marcador precisa ser provada (a abertura e a listagem da pasta), pois uma verificação de existência também responde "não" sob acesso negado. A cópia isolada registra o caminho em `isolation.log`, identifica-se no título e não disputa a instância única do usuário (`CAPPARSE_ISOLATED_INSTANCE` distingue cópias simultâneas). O build Release não contém nada disso.
- **Defeito encontrado e corrigido**: o cartão da primeira execução anunciava "Modo Direto ativado" antes de aplicar, mesmo que depois fosse recusado (completa o P2). A escolha agora é aplicada no clique e o cartão mostra o resultado real; fechar a janela não aplica nada.
- **Débitos técnicos anteriores ao R3 (tratados na Missão 08, §80)**:
  - **T1**: `App.OnStartup` continua depois de um aviso modal (atalho de captura ocupado) mesmo que o aplicativo já esteja encerrando: tenta registrar os atalhos diretos sem `GlobalHotkey` e abre um segundo aviso, mantendo o processo vivo até ser dispensado.
  - **T2**: o texto do atalho na `MainWindow` não é atualizado após o registro na abertura; só na próxima publicação de estado.
  - **T3**: na primeira execução, escolher o Modo Tradicional não altera o modo; com um arquivo que já tenha o Modo Direto ativo e a apresentação pendente, o texto não corresponde.
- **Travamento da suíte (investigação encerrada)**: uma ocorrência, causa provável não comprovada no carregador de DLLs do Windows durante o início do driver de vídeo pelo WPF.
- **Defeito encontrado na validação manual e corrigido (achado R8)**: não era possível gravar uma combinação já registrada por outra ação. Não havia validação antecipada: o Windows consumia a combinação registrada e disparava a ação. Os atalhos agora são suspensos durante a gravação (`HotkeyRecording`, `GlobalHotkey.Suspend/Resume`) e só voltam com as teclas soltas, para a repetição automática não os disparar. A troca de combinações entre ações (resultado único) deixou de ser recusada, e o rollback dela passou a ser completo (`DirectHotkeyApplier`). A unicidade é decidida apenas ao salvar (`SettingsValidation`).
- **Evidências finais**: suíte completa executada uma única vez por configuração, com 782/782 em Debug e 774/774 em Release (a diferença são os testes do isolamento, só de Debug); builds com 0 erros. Validação automatizada do aplicativo isolado: 179 verificações em 24 cenários mais 26 em 4 cenários reexecutados. Validação manual do usuário no perfil isolado: 6 de 6 passos (o passo 6 revelou o defeito R8 e foi repetido após a correção). A validação automatizada antecede a correção do R8. A suíte completa antecede duas correções da revisão final (ausência provada do marcador de isolamento e nomes JSON repetidos em qualquer nível), verificadas pelos testes de Settings e da primeira execução: 244/244 em Debug e 227/227 em Release.

---

# 80. Missão 08 — ciclo de vida do startup, atalhos exibidos e primeira execução (publicada em `origin/main`: código em `cd0831d`, junto com a Missão 09; documentação em `7a78b36`; validação manual: os cinco cenários passaram)

Base: `7e456b4` = `origin/main`, working tree só com `CLAUDE.md` e `.claude/` não rastreados. Trata os débitos T1–T3 de §79.3.

## 80.1 Diagnóstico e causas-raiz

- **T1 — startup continua depois de um aviso modal.** `OnStartup` registrava os atalhos e mostrava o aviso de falha **no meio** da sequência (`RegisterCaptureHotkey` → `RegisterDirectHotkeys` → primeira execução). O `MessageBox` bombeia mensagens com a pilha do startup suspensa; a bandeja já existe, então "Sair" (ou o fim da sessão do Windows) podia processar `Shutdown()` e até `OnExit` (que libera `GlobalHotkey` e o mutex) enquanto o aviso estava aberto (demonstrado por código; não reproduzido em execução). Ao fechar o aviso, o startup seguia: registrava a próxima família (sem `GlobalHotkey`, todas falham → segundo aviso), executava `BeginFirstRun` (gravando o arquivo de configurações) e abria a `FirstRunWindow` de um aplicativo que estava saindo. Causa-raiz: não havia estado de ciclo de vida; o único sinal, `Dispatcher.HasShutdownStarted`, só fica verdadeiro quando o Dispatcher para, depois de `OnExit` — `Application.Shutdown()` apenas posta o pedido.
- **T2 — dica de atalho desatualizada na `MainWindow`.** A dica era calculada no construtor da janela, que é criada **antes** do registro dos atalhos, e só era recalculada no próximo `OcrStateChanged`; vários pontos chamavam `PublishOcrState()` apenas para atualizar a dica (o que também apagava o feedback "Texto copiado!"), e no `ApplySettings` isso acontecia no meio da transação, com as configurações antigas ainda em vigor. No Modo Direto `ActiveHotkey` é nulo por definição, e a dica dizia "pelo menu da bandeja" — cujo item "Capturar" o modo desabilita. A nota das Configurações tinha o mesmo defeito ("O atalho global não pôde ser registrado" no Modo Direto). Causa-raiz: três textos derivados por conta própria de `ActiveHotkey`, sem modelo comum nem notificação própria.
- **T3 — primeira execução sobre Modo Direto ativo.** O botão "Modo Tradicional" apenas fechava a janela; "Agora não" dizia continuar no Modo Tradicional; o texto "como capturar" apontava para a bandeja. Com um arquivo que já tinha `DirectModeEnabled = true` e `FirstRunPresented` ausente (editado à mão, ou cuja gravação do flag falhou), o usuário escolhia Tradicional e continuava no Modo Direto. Causa-raiz: a janela presumia o estado de uma instalação nova.

## 80.2 Arquitetura implementada

- **`AppLifecycle`** (`src/CapParse/AppLifecycle.cs`): `Starting → Running → ShuttingDown`, este final e marcado no **pedido** de encerramento (`ExitApplication`, falha do mutex, e `OnExit` para encerramentos que não passam pela bandeja). `App.IsShuttingDown` = lifecycle ∨ `HasShutdownStarted` substitui todas as verificações de `HasShutdownStarted` e o antigo `_isShuttingDown`. Guardados: `StartCapture` (um `WM_HOTKEY` enfileirado antes de "Sair" não abre overlay), `ShowSettings`, `RestoreMainWindow`, a primeira execução, avisos, toasts, e `SettingsWindowClosed` (não re-registra um atalho que `OnExit` vai liberar). `ExitApplication` é idempotente; o ícone da bandeja também é descartado em `OnExit`.
- **`StartupSequence`** (mesmo arquivo): o fim do startup, testável por delegados — registrar sem UI → publicar os atalhos → no máximo **um** aviso → se o encerramento foi pedido durante o aviso, parar → primeira execução → `Running`. O aviso tem a `MainWindow` como dona, para que o fechamento das janelas no encerramento também o feche **[Validado manualmente em 2026-12-02, §80.5 cenário 1]**.
- **`StartupHotkeys`** (`Configuration/`): o registro do startup das duas famílias (textos de aviso movidos do `App` sem alteração), retornando a mensagem em vez de mostrá-la.
- **`ShortcutStatus`** (`Configuration/`): a única descrição dos atalhos em vigor — configurações comitadas + modo pendente da janela de configurações + registros vivos —, calculada sob demanda (`App.Shortcuts`, nunca armazenada). Fornece a dica da `MainWindow`, o texto "como capturar" da primeira execução, a nota de registro das Configurações, o estado do item "Capturar" e os dados do tooltip. `App.ShortcutsChanged` é disparado após o registro do startup, após aplicar (`SettingsSession.Changed`) ou desfazer uma alteração, na mudança do modo pendente, no fechamento das Configurações e quando um registro se perde ao retomar a gravação. A `MainWindow` deixou de recalcular a dica em `OcrStateChanged`, e os `PublishOcrState()` usados só para isso foram removidos.
- **`FirstRunMode`** (`Configuration/`): aplica a escolha pela mesma transação das Configurações (gravação automática, que nunca substitui conteúdo não compreendido). Direto liga o modo, **Tradicional desliga** o modo quando ele está ativo, e um modo já em vigor não grava nada. A `FirstRunWindow` recebe se o Modo Direto já está ativo (a nota de "Agora não" diz que ele é mantido) e mostra o cartão de resultado também para o Tradicional quando algo foi aplicado; sucesso só depois de aplicar e salvar, com os textos de `SettingsNotice.ForFirstRunTraditionalMode` para "só nesta sessão", recusado e rejeitado.

## 80.3 Comportamentos de interface alterados

- Dica da `MainWindow` (agora com quebra de linha): Tradicional com atalho → "Capture uma região ({atalho}) …"; Tradicional sem atalho → bandeja (como antes); Tradicional com Modo Direto pendente nas Configurações → "A captura fica pausada …"; Modo Direto → lista dos atalhos diretos registrados ("Modo Direto: {atalho} — {ação}; …"), ou orientação para configurar/revisar os atalhos. Nunca aponta para a bandeja quando o item "Capturar" está desabilitado.
- Nota do atalho de captura nas Configurações: no Modo Direto (pendente) "fica desativado; a combinação salva é preservada"; com o Modo Direto comitado e Tradicional pendente, "será registrado quando o Modo Tradicional for salvo". As falhas reais continuam com os textos anteriores.
- Primeira execução: descrita em `ui.md` §23.
- O aviso de atalho ocupado do startup agora aparece depois do registro das duas famílias e tem a janela principal como dona (modal sobre ela).

## 80.4 Testes

- Novos (49): `StartupSequenceTests` (12: fases do lifecycle; ordem do startup; reprodução de T1 com "Sair" durante o aviso — nenhum registro posterior, um aviso, sem primeira execução; registro do startup sem UI e com um único aviso), `ShortcutStatusTests` (23: abertura, salvar, cancelar, modo pendente, rejeição, alternância Tradicional↔Direto, reinício sobre o mesmo arquivo, textos, guarda comum com a bandeja), `FirstRunModeTests` (8: arquivo existente com `DirectModeEnabled = true` antes da apresentação — sucesso, falha de escrita, arquivo travado, rejeição, modo já em vigor, reinício), e 6 em `FirstRunWindowTests` (cartão do Tradicional, nota de "Agora não", persistência real pela janela).
- Ajustados: `FirstRunWindowTests` passa a usar a nova assinatura da janela; o teste de persistência do Modo Direto agora passa por `FirstRunMode`, o mesmo caminho da produção.
- Limitação: a lógica antiga estava dentro do `App`, que a suíte não instancia; os testes cobrem as unidades extraídas e não foram vistos falhar contra o código anterior.
- Portão final (2026-12-02, depois da validação manual, com o código idêntico ao validado): build e suíte completa uma vez por configuração — **836/836 Release** e **853/853 Debug**, 0 erros. Artefatos: `CapParse.dll` Release `646C4D0E5136D21E5FE93D2B27E9EACF361082457CC4A8B7EE1C36C0026FB53D`; `CapParse.dll` Debug `EEB17D9B…`, idêntico ao da cópia validada manualmente; `CapParse.exe` `1D495561…`, o lançador nativo do .NET, igual nas duas configurações (o código está no `.dll`).
- Resultados anteriores: testes das áreas afetadas 162/162 (Debug); suíte completa uma vez por configuração — **853/853 Debug** e **836/836 Release**; builds com 0 erros e apenas o aviso preexistente xUnit2020; `git diff --check` limpo; o binário Release não contém as cadeias do perfil isolado.

## 80.5 Validação manual (usuário, perfil isolado de Debug)

Estado em 2026-12-02: **os cinco cenários passaram** (1, 2a, 2b, 3, 4 e 5).

Executável validado: cópia isolada em `%TEMP%\CapParse-M08-Validation\app\CapParse.exe` (SHA-256 `1D495561C9FE7E7D199D5426C57E540298F07BE93F0FA4B245BBAAC3DC27FD9F`; `CapParse.dll` `EEB17D9B81A88B0A12D7E18E3F91E2D7D627CB096F066421A2820B950A65F7C5`), perfil em `%TEMP%\CapParse-M08-Validation\profile`.

1. **[PASSOU — validação manual do usuário, 2026-12-02]** Com a combinação de captura ocupada por outro aplicativo: iniciar, e com o aviso aberto escolher "Sair" na bandeja — o processo deve terminar (o aviso deve fechar sozinho), sem segundo aviso nem primeira execução.
   - Procedimento: um segundo processo registrou `Ctrl + Shift + X`; a cópia isolada foi iniciada (título "CapParse — PERFIL ISOLADO") e mostrou o aviso de falha no registro; **sem clicar em OK**, com o aviso aberto, o usuário escolheu Sair no ícone da bandeja; o aviso fechou sozinho e o processo encerrou.
   - Resultado: comportamento central do T1 validado — o encerramento pedido pela bandeja durante o aviso modal interrompe a inicialização, fecha o aviso e encerra o processo.
   - Histórico: uma primeira execução, em que o aviso foi confirmado antes de Sair, só comprovava o encerramento após o aviso; a repetição acima cobre o caso com o aviso aberto.
2. Mesma situação, dispensando o aviso: a dica da janela principal deve mostrar o atalho padrão ativo.
   - Para que "o atalho padrão ativo" seja observável, a combinação salva precisa ser diferente da padrão. Dividido em 2a (só a salva ocupada → o padrão assume) e 2b (salva e padrão ocupados → nenhum atalho; a dica aponta para a bandeja).
   - **2a — [PASSOU — validação manual do usuário, 2026-12-02]** Perfil com captura `Ctrl + Alt + X` (só a linha `"Modifiers"` alterada; anterior guardado em `settings.json.pre-cenario2`), bloqueada por um processo independente. Observado: aviso de que o atalho padrão `Ctrl + Shift + X` estava ativo; após OK, a dica mostrou "Capture uma região (Ctrl + Shift + X) para reconhecer o texto.". Evidência técnica: `isolation.log` (pid 4724, 08:30:59, perfil isolado). Com a instância ainda aberta, uma sondagem confirmou `Ctrl + Shift + X` ocupado por ela, coerente com o padrão de fato registrado. O `settings.json` não foi gravado. Trace (gravado em `trace-cenario5.log`, porque a abertura usou o lançador do cenário 5): `load status Loaded` 08:30:59 → `startup ended in phase Running` 08:31:16, cerca de 17 s depois, o tempo do aviso aberto até o OK → `shutdown requested (tray exit)` 08:33:41.
     - *Correção:* um registro anterior desta entrada dizia que a abertura não tinha trace e que, depois do "Sair" relatado, o processo seguia ativo como numa janela fechada pelo X. Estava errado. O trace estava no outro arquivo, e a listagem de janelas foi feita antes do "Sair": o encerramento pela bandeja ocorreu às 08:33:41.
   - **2b — [PASSOU — validação manual do usuário, 2026-12-02]** Mesmo perfil (`Ctrl + Alt + X`), com um processo independente segurando `Ctrl + Alt + X` e `Ctrl + Shift + X` desde antes da abertura até depois do encerramento; uma sondagem separada confirmou as duas ocupadas antes da abertura e livres depois da liberação. Observado: aviso de que o atalho não pôde ser registrado e de que a captura continua pela bandeja; após OK, a dica orientou a captura pelo menu da bandeja, sem anunciar atalho ativo; "Capturar" habilitado; encerramento pelo "Sair". Trace (`trace-cenario5.log`, pid 27028): `load status Loaded` 08:35:01 → `startup ended in phase Running` 08:35:11, depois do aviso → `shutdown requested (tray exit)` 08:35:16. O `isolation.log` confirma o perfil isolado e o `settings.json` não foi gravado. O trace não registra o resultado de cada registro nem o texto da dica: o "nenhum atalho registrado" decorre de as duas combinações estarem com o bloqueador durante toda a sessão.
3. **[PASSOU — validação manual do usuário, 2026-12-02]** Abrir com atalho livre: a dica mostra o atalho já na abertura.
   - Condições: nenhum CapParse aberto; `Ctrl + Shift + X` confirmado livre; perfil `DirectModeEnabled: false`, `FirstRunPresented: true`, captura `Ctrl + Shift + X` (`A18988C9…`).
   - Observado: logo na abertura, sem captura nem OCR, a dica mostrou "Capture uma região (Ctrl + Shift + X) para reconhecer o texto."; nenhum aviso de conflito.
   - Trace (`trace-cenarios-2-4.log`, pid 32056): `load status Loaded` → `startup ended in phase Running` (meio segundo depois, sem aviso) → `shutdown requested (tray exit)`. O `settings.json` não foi gravado e o `isolation.log` confirma o perfil isolado.
4. **[PASSOU — validação manual do usuário, 2026-12-02]** Alternar para Modo Direto com atalhos e salvar: a dica lista os atalhos; "Capturar" na bandeja desabilitado; ligar o toggle sem salvar mostra "pausada" e Cancelar volta ao texto anterior.
   - Estado inicial: perfil no Modo Tradicional com `Ctrl + Shift + X` e sem atalhos diretos (`A18988C9…`; anterior em `settings.json.pre-cenario4`); `Ctrl + Shift + X` e `Ctrl + Alt + 1/2/3` confirmados livres. Ordem B → C → A, porque "pausada" só existe com o Tradicional salvo e o Direto pendente.
   - **Primeira sessão (pid 3424, 08:38–08:47; trace em `trace-cenario5.log`).**
     - **B:** "Capturar" desabilitado ao ligar o toggle, mas a dica ficou coberta pela janela de Configurações. Inconclusivo nesta sessão. Pelo código, o mesmo `PublishShortcuts()` que desabilita o item dispara `ShortcutsChanged` em seguida, e fora do startup não há outro caminho que desabilite o item.
     - **C:** dica de volta ao texto original e "Capturar" habilitado.
     - **A:** atalhos `Ctrl + Alt + 1` (copiar imagem), `Ctrl + Alt + 2` (OCR + copiar texto) e `Ctrl + Alt + 3` (salvar imagem); a dica listou os três; "Capturar" desabilitado. O trace registra `apply outcome Applied` às 08:46:03, e o arquivo foi gravado no mesmo instante com `DirectModeEnabled: true`, os três slots (`Modifiers 3`, `Key 49/50/51`) e `Ctrl + Shift + X` preservado, sem backup (nada a substituir).
   - **Repetição do B (pid 27152, 08:50–08:51; `trace-cenarios-2-4.log`).** Pelas Configurações, Modo Direto desligado e salvo: `apply outcome Applied` às 08:50:48, `DirectModeEnabled: false`, slots diretos preservados — a troca Direto → Tradicional também foi exercitada. Com a janela principal visível, ligar o toggle sem salvar mostrou "A captura fica pausada enquanto o Modo Direto não for salvo ou cancelado nas Configurações."; Cancelar e encerramento pela bandeja (`shutdown requested (tray exit)` às 08:51:46). Toggle e Cancelar não gravaram nada.
5. **[PASSOU — validação manual do usuário, 2026-12-02, segunda tentativa]** Perfil com `DirectModeEnabled: true` e sem `FirstRunPresented`: a apresentação descreve o Modo Direto; "Modo Tradicional" mostra "Modo Tradicional ativado…", a bandeja volta a permitir "Capturar" e, ao reabrir, o modo é Tradicional sem nova apresentação.
   - **Primeira tentativa (08:07) — inconclusiva.** Depois da escolha do Tradicional, o "Capturar" da bandeja não estava utilizável e o arquivo continuou com `DirectModeEnabled: true` (só `FirstRunPresented` foi gravado, pelo startup). Não havia trace, e a mensagem do cartão se perdeu com o reinício. Causa provável, não comprovada: o processo que ocupava `Ctrl + Shift + X` no cenário 1 ainda estava ativo. Ativar o Tradicional exige registrar essa combinação; sem ela, a transação é rejeitada (`CaptureHotkeyCoordinator.ApplyPlan` → `HotkeyRecovery.Resolve` sem alternativa) e desfeita, sem gravar nada. O app manteve o estado persistido, o efetivo e o da bandeja coerentes (Modo Direto) e não anunciou sucesso. Estado deixado guardado em `profile\settings.json.pre-cenario5b`.
   - **Segunda tentativa (08:18) — condições controladas.** Nenhum processo CapParse aberto; `Ctrl + Shift + X` confirmado livre (registro e liberação imediatos); perfil restaurado para `DirectModeEnabled: true` e `FirstRunPresented: false`, conferido pelo `SettingsStore` da cópia (`Loaded`); aberto com `CAPPARSE_TRACE` (`%TEMP%\CapParse-M08-Validation\trace-cenario5.log`).
   - **Observado pelo usuário:** apresentação exibida; após "Modo Tradicional", "Capturar" habilitado na bandeja imediatamente; Sair; ao reabrir, Modo Tradicional sem nova apresentação.
   - **Evidência técnica:** o trace da primeira sessão (pid 18632) registra `Settings: load status Loaded`, `startup ended in phase Running`, `Settings: apply outcome Applied` às 08:18:19 e o balão informativo exibido. O `settings.json` foi gravado às 08:18:19 com `DirectModeEnabled: false` e `FirstRunPresented: true`, byte a byte igual ao arquivo de antes do cenário (`A18988C9…`). A segunda sessão (pid 23660) registra `load status Loaded`, `startup ended in phase Running` e nenhum `apply outcome`, ou seja, não houve primeira execução nem gravação (o arquivo continua com o horário 08:18:19). As duas sessões terminaram por "Sair" (`shutdown requested (tray exit)`), e o `isolation.log` confirma o perfil isolado nas duas.
   - **Débito de produto (não alterado):** a escolha do Tradicional, e a troca Direto → Tradicional nas Configurações, é rejeitada quando a combinação de captura está ocupada, embora o startup aceite o Modo Tradicional sem atalho (§80.6).

## 80.6 Débitos remanescentes

- Abertos de §79/CLAUDE.md: R1, R4, R5, R6, R7, R9, R10, R11.
- A mensagem de sucesso do Modo Direto na primeira execução ("Configure pelo menos um atalho") presume nenhum slot configurado; com slots já salvos no arquivo ela é imprecisa (não falsa sobre o modo).
- Rejeição da escolha Tradicional quando a combinação salva está ocupada: segue a semântica existente da transação (exige a combinação pedida), e a mensagem explica que o Modo Direto continua ativo.

---

# 81. Missão 09 — iniciar com o Windows (publicada em `origin/main`: código em `cd0831d`, junto com a Missão 08; documentação em `7a78b36`; validada no Debug isolado e no Registro real)

As Missões 08 e 09 foram commitadas juntas: vários arquivos têm trechos das duas, e um commit intermediário só com a Missão 08 nunca teria sido compilado nem testado.

## 81.1 Objetivo e decisões

Opção "Iniciar com o Windows" na primeira execução, nas Configurações e na bandeja, com o lançamento automático sempre minimizado na bandeja. Decisões tomadas na missão:

- **Mecanismo:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, valor `CapParse`, comando `"<Environment.ProcessPath>" --autostart`. Sem administrador; sem tarefa agendada nem atalho na pasta Inicializar.
- **Três estados separados:** preferência (`StartWithWindowsEnabled` no settings, dono `SettingsSession`), entrada real (`WindowsStartupManager.GetState()`) e resultado da sincronização (`StartupSyncResult`). As interfaces mostram o estado real.
- **Consistência JSON × Registro:** a entrada muda no último passo do `ActivateSettings` (depois da preparação da gravação e dos atalhos); falha do Windows com preferência alterada rejeita tudo; falha só de escrita do arquivo vale para a sessão e é desfeita pela reconciliação do próximo início; preferência inalterada nunca bloqueia um salvamento. Garantias completas em `architecture.md` §29.1.
- **Bandeja e primeira execução** aplicam na hora, pela mesma transação, com gravação automática (nunca substituem conteúdo não compreendido; as Configurações fazem isso com backup).
- **Novo item "Abrir CapParse"** na bandeja: exigido para abrir a janela pelo menu quando o app iniciou minimizado.
- **Lançamento automático:** sem janela principal, sem primeira execução (não marcada como mostrada), sem modal no logon — o aviso de atalho espera a janela principal; segunda instância automática sai em silêncio.
- **Debug:** nunca usa o `Run` real. Perfil isolado → `IsolatedStartupRegistry` (arquivo `startup-registry.txt` no perfil); Debug sem perfil → indisponível (toggle e item da bandeja desabilitados).

## 81.2 Arquivos

- Novos: `Platform/StartupRegistry.cs` (`IStartupRegistry`, `RunKeyStartupRegistry`, `IsolatedStartupRegistry` só Debug, `StartupRegistryFactory`), `Configuration/WindowsStartupManager.cs`, `Configuration/StartWithWindows.cs`; testes `WindowsStartupManagerTests`, `StartWithWindowsTests`, `StartupLaunchTests`, `StartWithWindowsWindowTests`.
- Alterados: `AppSettings`/`SettingsDocument` (campo), `SettingsNotice`, `AppLifecycle.cs` (`LaunchPlan`), `App.xaml.cs`, `TrayMenu`, `SettingsWindow.xaml(.cs)`, `FirstRunWindow.xaml(.cs)`; testes `TrayMenuTests` (ordem e itens novos) e `SettingsDocumentTests` (o teste por reflexão exige o campo novo).

## 81.3 Testes

- A suíte cresceu 74 testes em Debug (73 em Release), cobrindo: estado inicial, ativar, desativar, idempotência, caminhos com espaços, entrada ausente/existente/obsoleta, falhas de leitura, escrita e remoção, escrita que não confere (desfeita), executáveis inválidos, sincronização JSON × Registro (aplicado, rejeitado, só sessão, recusado, cancelado, reparo, reconciliação no início), Salvar/Cancelar nas Configurações, bandeja, primeira execução, lançamento automático × manual e proteção do Debug isolado.
- Nenhum teste abre o Registro: `FakeStartupRegistry` em memória; em Release só o tipo do `RunKeyStartupRegistry` é verificado.
- Resultados (2026-12-02): suíte completa **927/927 Debug** e **909/909 Release**; builds com 0 erros e apenas o aviso preexistente xUnit2020. O binário Release não contém `IsolatedStartupRegistry` nem as cadeias do perfil isolado.
- Limitação: o `App` não é instanciado pela suíte; a composição (startup minimizado, reconciliação, bandeja) depende da validação manual.

## 81.4 Validação manual

**Resultado em 2026-12-02:**
- **Primeira tentativa no perfil M08 — inconclusiva por executável desatualizado.** A cópia `CapParse-M08-Validation` era a build da Missão 08 (`CapParse.dll` `EEB17D9B…`, 07:33), sem nenhum tipo ou texto da Missão 09. Por isso a opção não aparecia na bandeja. A composição no código estava correta.
- **Debug isolado — PASSOU (relato do usuário).** Ambiente novo `%TEMP%\CapParse-M09-Validation` (`CapParse.dll` `BC63BDEE…`, perfil próprio). Antes da entrega, a composição foi conferida com o código da própria cópia, sem abri-la: perfil resolvido pelo isolamento oficial; `IsolatedStartupRegistry` com `profile\startup-registry.txt`; comando `"…\CapParse-M09-Validation\app\CapParse.exe" --autostart`; estado inicial `NotRegistered`; menu real com "Iniciar com o Windows" desmarcado e habilitado; ida e volta criando e removendo o arquivo só no perfil. O usuário relatou a validação funcional concluída com sucesso; os detalhes de cada passo não foram registrados aqui.
- **Registro real — PASSOU.** Cópia Release `%TEMP%\CapParse-M09-Release-Validation` (`CapParse.dll` `54785C61…`). O CapParse Release **não foi aberto**: ele usa o settings real, e o Release não tem perfil independente. Um harness descartável chamou o código de produção da cópia (`StartupRegistryFactory` → `RunKeyStartupRegistry` → `WindowsStartupManager`):
  - Antes: valor `CapParse` ausente; 10 valores na chave `Run`.
  - Ativar: valor `CapParse`, `REG_SZ`, dados `"C:\Users\…\CapParse-M09-Release-Validation\app\CapParse.exe" --autostart`; 11 valores. A segunda ativação não alterou dados nem contagem. Conferido também com `reg query`.
  - Gerenciador de Tarefas (conferência visual do usuário): "CapParse.exe", Habilitado, impacto Não medido. Nada foi alterado ali, então `StartupApproved` não foi tocado.
  - Desativar, só depois de confirmar que os dados eram exatamente os da cópia: estado `NotRegistered`, 10 valores, `reg query` sem o valor. O Registro voltou ao estado original.
- **Não validado com o binário Release:** a execução com `--autostart` (sem janela, na bandeja). Exigiria o settings real. O caminho de código é o mesmo do Debug, exceto a fábrica da lista e o caminho do arquivo de configurações.

Roteiro usado no perfil isolado de Debug (o `Run` real não é tocado; a entrada fica em `profile\startup-registry.txt`):
1. Primeira execução: opção desligada; ligar → arquivo de entrada criado com `"…\app\CapParse.exe" --autostart`; escolher um modo depois não altera a opção.
2. Configurações: o toggle mostra o estado; mudar sem salvar não altera o arquivo de entrada; Cancelar mantém; Salvar aplica.
3. Bandeja: "Iniciar com o Windows" marcado conforme a entrada; clicar alterna e persiste; "Abrir CapParse" restaura a janela.
4. Lançamento com `--autostart`: nenhuma janela, nem na barra de tarefas; ícone na bandeja; atalhos ativos; "Abrir CapParse" mostra a janela; com atalho ocupado, o aviso aparece só ao abrir a janela.
5. Registro real: feito pelo harness, conforme descrito acima, sem abrir o Release e sem reiniciar a sessão do Windows.

## 81.5 Débitos e limitações

- A desativação pelo Gerenciador de Tarefas/Configurações do Windows (`…\Explorer\StartupApproved\Run`) não é lida: com a entrada desativada lá, o CapParse a mostra como registrada.
- Abrir o CapParse manualmente com uma instância automática já em execução mostra "Já existe uma instância" em vez de trazer a janela.
- Duas cópias do executável em locais diferentes disputam a mesma entrada: a última aberta com a preferência ligada a assume (reconciliação).
- Uma escolha pela bandeja com o arquivo parcialmente não compreendido é recusada (gravação automática); a mensagem orienta a usar as Configurações.
- Versões misturadas: uma versão anterior que salve as configurações (a beta.4 e anteriores regravam o arquivo inteiro) descarta `StartWithWindowsEnabled`; no início seguinte desta versão, a preferência lida é desligada e a entrada é removida.
- Não validados com binários Release: a execução com `--autostart` e o pacote single-file gerado pelo script de publicação. Ambos exigem o settings real e ficam para a preparação da beta, com decisão específica do usuário.

---

# 82. Publicação da v0.1.0-beta.5

Publicada em 2026-12-02 e registrada na época como **pre-release**; em 2026-12-11 a release está marcada como **estável** e **"Latest"** no GitHub (ver §82.1). Contém R2, R3 e as Missões 08 e 09 (§79–§81).

## 82.1 Dados da publicação

- **Tag:** `v0.1.0-beta.5`, anotada (objeto `17e4499`) → commit de preparação `ce35241` (`chore: prepare beta.5 release`), o mesmo registrado no binário (`ProductVersion` `0.1.0-beta.5+ce35241c4116de904830e382110647afd7832b23`).
- **Release:** https://github.com/Sweetcheat/CapParse/releases/tag/v0.1.0-beta.5 — nome `CapParse v0.1.0-beta.5`, `prerelease: true`, `draft: false`, `published_at` `2026-12-02T13:11:58Z` (API pública do GitHub). A release foi criada pelo usuário pela interface web (o GitHub CLI não está instalado neste ambiente). Ela foi publicada inicialmente como estável e marcada como pre-release em seguida, também pelo usuário; a API confirmou `prerelease: true` antes do registro desta seção. *(Estado posterior, conferido em 2026-12-11 na M-CLEAN4: a release está publicada como **estável**. A página pública responde HTTP 200 e exibe o rótulo "Latest", sem o rótulo "Pre-release"; a API pública devolve `prerelease: false` e `draft: false`, e `releases/latest` devolve `v0.1.0-beta.5`. A marcação de pre-release registrada acima não está mais em vigor, e a documentação que descrevia a beta.5 como pre-release ficou divergente da classificação publicada; não se sabe quem nem quando alterou a marcação. Nada foi alterado no GitHub.)*
- **Pacote:** `CapParse-v0.1.0-beta.5-win-x64.zip`, 104.778.470 bytes, SHA-256 `0d6a4e86a6a4f4193a26a61ae88a87ed340aa7e99baa7cd31f85fac5f900e7dc`. O asset da release tem estado `uploaded`, o mesmo tamanho e o `digest` `sha256:` igual ao pacote local. Download: https://github.com/Sweetcheat/CapParse/releases/download/v0.1.0-beta.5/CapParse-v0.1.0-beta.5-win-x64.zip

## 82.2 Pacote

- Gerado pelo script oficial `build/publish-win-x64.ps1` a partir de `ce35241`: build Release com 0 erros (só o aviso preexistente xUnit2020), **909/909** testes Release, publish win-x64 self-contained single-file, remoção dos 3 modelos v5 não usados.
- Conteúdo (5 entradas, como na beta.4): `CapParse.exe` (191.906.966 bytes) e os modelos `models\v5\ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx`, `models\v6\PP-OCRv6_det_small.onnx`, `models\v6\PP-OCRv6_rec_small.onnx`, `models\v6\ppocrv6_dict.txt`. Cada entrada é idêntica à saída do publish; os modelos são idênticos aos do repositório e aos da beta.4. Sem PDB, `.lib` ou arquivos de desenvolvimento.
- Executável inspecionado sem executar: bundle single-file com o runtime e as nativas embutidos; `CapParse.dll` do publish embutido byte a byte; textos das Missões 08/09 presentes; nenhuma cadeia ou tipo do perfil isolado de Debug.
- Os ZIPs da beta.3 e da beta.4 em `build/dist` ficaram inalterados (conferidos por hash).
- Validação manual do pacote pelo usuário (relato, 2026-12-02): inicialização normal; ativar "Iniciar com o Windows" adiciona o CapParse aos Aplicativos de Inicialização do Gerenciador de Tarefas e desativar remove a entrada; fluxo de inicialização correto.

## 82.3 Documentação

- README (PT/EN): beta.5 como pacote publicado (pre-release) *(rótulo retirado do README em 2026-12-11, na M-DOC1, por divergir da classificação publicada; ver §82.1)*, selo, "Como executar a beta 5" / "Running beta 5" com os links da release e do ZIP e o SHA-256; a beta.4 permanece citada com o seu SHA-256.
- Notas da release (PT/EN) publicadas na própria release: novidades, correções, limitações conhecidas, instruções de execução e atualização, tamanho e SHA-256.

---

# 83. beta.6 — UX & Interface (publicada em `origin/main` em `094ed29`; sem tag nem release)

Seis commits de interface e experiência, criados em 2026-12-07 e enviados a `origin/main` em 2026-12-08 com `git push origin main:main` (`69916e7..094ed29`, sem force). Depois do push, `main` e `origin/main` estão no mesmo commit, `094ed2958075e097f1100b1cc66f41d2c181e520`. **Nenhuma tag e nenhuma release foram criadas**, e `<Version>` continua `0.1.0-beta.5`: "beta.6" é o nome da linha de trabalho, ainda não um pacote. Empacotá-la exige o bump da versão e as etapas de §9 do `CLAUDE.md`, cada uma com autorização própria.

## 83.1 Commits e missões

A correspondência entre commit e missão vem dos rótulos `M-UX` que os próprios commits escreveram em `ui.md` e `architecture.md` (as mensagens de commit não citam a missão). Não há registro de M-UX5 nem de M-UX6.

| Ordem | Commit | Missão | Resultado |
|---|---|---|---|
| 1 | `44da14b` feat: present the result window after a traditional capture | M-UX1 | Uma seleção tradicional confirmada (com crop) inicia o OCR e apresenta a janela principal pela mesma entrada da bandeja (`RestoreMainWindow`), já no estado "Reconhecendo…". Falha de OCR vira toast de falha, não diálogo modal. O Modo Direto nunca apresenta a janela. Novas classes puras `CaptureCompletionPolicy` e `CaptureConfirmationPolicy`. |
| 2 | `b773ca3` refactor: share the common window styles in Themes/Controls.xaml | M-UX0 | Estilos comuns às três janelas (botões, itens de lista, cabeçalhos) num dicionário único, incorporado em cada `Window.Resources` e não no `App.xaml` (`architecture.md`, estilos de controle compartilhados). |
| 3 | `e8547b5` feat: compact the settings window with a fixed footer and explicit switches | M-UX2 | Configurações compactas: só as seções rolam e o rodapé (aviso, Salvar, Cancelar) fica sempre visível. Interruptores com o estado escrito ("Ativado"/"Desativado") e botões de opção. Esc cancela, exceto durante a gravação de um atalho; Enter não salva. |
| 4 | `d6575e6` feat: improve first-run guidance and direct mode tray experience | M-UX3 | A primeira execução diz como capturar no modo escolhido e oferece "Configurar atalhos" quando o Modo Direto fica sem atalho que funcione. O botão "Agora não" foi removido: fechar a janela mantém o modo em vigor. Na bandeja, o "Capturar" desabilitado diz o motivo e há o item "Configurar atalhos do Modo Direto…". |
| 5 | `26105be` feat: restore existing instance when launching CapParse again | M-UX7 | Uma segunda execução manual sinaliza a instância em execução por um evento nomeado (`<mutex>.Restore`, `Platform/InstanceRestoreChannel`), que apresenta a janela principal; a segunda execução sai sem mensagem. Só sem resposta em cerca de 2 s (`InstanceHandoff`, 20 × 100 ms) ela mostra "Já existe uma instância…". Uma segunda execução automática sai em silêncio. Trata o débito de §81.5 "abrir manualmente com uma instância automática já em execução". |
| 6 | `094ed29` feat: improve main window layout and capture feedback | M-UX4 | Cancelar uma seleção não muda nada (decisão D3, `UI/LastCapture`): imagem, texto e feedback anteriores permanecem. Janela principal ajustada à área de trabalho, mensagens de estado puras (`ResultStatus`), feedback inline com regiões dinâmicas para leitor de tela (`ActionFeedback`) e `CenteredWrapPanel`. |

Detalhes de comportamento: `ui.md` (§4 bandeja, §8 cancelamento, §10 janela principal, §14 Configurações, §17 toast, §23 primeira execução) e `architecture.md` (canal de restauração, estilos compartilhados).

## 83.2 Testes

- Último relatório de missão (M-UX4, informado pelo usuário): **1075/1075 Debug** e **1057/1057 Release**, sem três classes que registram hotkeys globais reais.
- Revisão consolidada antes do push (2026-12-08, sobre `094ed29`), sem as classes `GlobalHotkeyTests`, `GlobalHotkeyStaleMessageTests` e `HotkeyRecordingTests` (as únicas com `new GlobalHotkey()`): **1080/1080 Debug** e **1062/1062 Release**. Os testes não alteraram arquivos versionados. A diferença de +5 em relação ao M-UX4, nas duas configurações, não foi investigada; a hipótese é um conjunto diferente de classes excluídas.
- A suíte completa, com as classes de hotkey real, não foi executada nesta linha de trabalho.
- Testes novos: `CaptureCompletionTests`, `CaptureConfirmationTests`, `SharedControlStylesTests`, `SettingsWindowLayoutTests`, `DirectModeGuidanceTests`, `FirstRunShortcutSetupTests`, `InstanceRestoreTests`, `MainWindowLayoutTests` e `CancelPreservesCaptureTests`. `InstanceRestoreTests` usa nomes de evento únicos por teste e não inicia processos.

## 83.3 Revisão consolidada (2026-12-08)

Veredito: aprovado com ressalvas, sem bloqueador. Achados como identificados na revisão, nenhum corrigido naquele momento (o estado posterior, quando houver, vem anotado no item):

- **A1 (P2, confirmado no código).** É o R4 agravado. Depois de uma falha de captura do Modo Direto, o OK do diálogo chama `StartCapture()` sem a ação (`App.xaml.cs`, bloco de falha de `StartCapture`). A nova tentativa corre como captura tradicional e, desde o M-UX1, também mostra "Captura pronta" e apresenta a janela principal: o Modo Direto passa a abrir a janela.
- **A2 (P3, confirmado no código).** O listener de restauração é criado logo depois do mutex e antes da `MainWindow`. Um sinal nesse intervalo é aceito, mas `RestoreMainWindow` não faz nada (`_mainWindow` nulo), e a segunda execução sai sem efeito visível.
- **A3 (P3, pré-existente).** Uma ação do Modo Direto substitui a imagem de `LastCapture` sem `PublishOcrState()`. A janela continua mostrando o texto anterior, e os botões de imagem passam a agir sobre o crop do Modo Direto. *(Estado posterior: A3 corrigido em `77262b9`, registrado e publicado na M-REL4; ver §87.)*
- Observado também: com um aviso de atalho adiado (lançamento por `--autostart`), `RestoreMainWindow` mostra uma `MessageBox` modal dentro do callback de conclusão da captura, quando `_captureInFlight` já é falso (reentrância possível). É o mesmo débito "aviso de atalho na primeira captura tradicional após autostart".

## 83.4 Validação manual pendente

Não há registro, nesta seção, de validação manual consolidada da beta.6. Dependem do usuário:
- duas execuções reais (restauração, instância minimizada, na bandeja e em encerramento);
- apresentação da janela após a captura;
- Configurações por teclado (Esc durante e fora de uma gravação);
- temas claro e escuro;
- leitor de tela e regiões dinâmicas;
- monitores pequenos e escalas altas.

## 83.5 Débitos conhecidos (não são objetivos obrigatórios da beta.7)

- **Abertos de §79:** R1, R4 (agravado por A1), R5, R6, R7, R9, R10 e R11.
- **Do M-UX4** (`ui.md` §10):
  - o ajuste à área de trabalho considera só o monitor primário;
  - o feedback inline não desaparece sozinho;
  - tamanho e posição da janela não são lembrados;
  - pontuação diferente entre o toast e a janela ("Imagem copiada." / "Imagem copiada!");
  - o `AccentButtonStyle` compartilhado deixa os botões de destaque 2 DIP mais baixos nas Configurações e na primeira execução;
  - o contraste do botão de destaque desabilitado precisa de investigação;
  - pequenos refinamentos visuais no histórico e nos estados vazios.
- **Da revisão:** A2, A3 e o aviso de atalho modal depois do `--autostart`. *(Estado posterior: A2 não confirmado na M-REL2, §85; A3 corrigido na M-REL4, §87.)*
- **Ainda válidos de §81.5:** `StartupApproved` não é lido; duas cópias disputam a entrada do `Run`; a recusa pela bandeja com o arquivo parcialmente não compreendido; versões misturadas.

## 83.6 Ponto de partida da beta.7 (prioridades identificadas, não decisões)

Prioridades levantadas na revisão consolidada. Nenhuma foi aprovada como missão nem implementada; cada uma passa pelo processo de §7 do `CLAUDE.md`.

1. **R4 + A1 — retry do Modo Direto** (recomendado primeiro, porque são relacionados). A nova tentativa deve preservar a ação original e nunca converter em silêncio uma captura do Modo Direto em tradicional, mantendo a regra de que o Modo Direto não apresenta a janela principal.
2. **A2 — restauração durante o startup.** Investigar uma forma confiável de preservar ou repetir um pedido que chega antes de a `MainWindow` existir.
3. **A3 — coerência entre imagem e texto.** Investigar como manter sincronizado o que a janela principal apresenta depois de uma ação do Modo Direto. *(Corrigido na M-REL4, `77262b9`; ver §87.)*

Os demais débitos de §83.5 seguem a sequência e as decisões pendentes já registradas no `CLAUDE.md` §11–§12.

---

# 84. beta.7 / M-REL1 — retry de captura preserva a ação e o modo (R4 + A1)

Implementação revisada e aprovada pelo usuário em 2026-12-08, commitada em `fd585b4` (`fix: keep the direct action and mode guard on capture retry`) e documentada em `2ec95ac`, ambos publicados em `origin/main`. (O texto original desta seção, escrito antes do commit, dizia "ainda não commitada".) Trata R4 (§79, `CLAUDE.md` §11) e A1 (§83.3). R5, A2, A3 e a reentrância durante o diálogo (S6, abaixo) ficaram fora do escopo e não mudaram.

## 84.1 Causa raiz

O `catch` de `App.StartCapture` chamava `StartCapture()` sem argumento quando o usuário confirmava o diálogo "Não foi possível capturar a tela". O parâmetro opcional `DirectAction action = DirectAction.None` é a única representação da ação, e `None` significa "tradicional". Por isso, um retry do Modo Direto virava captura tradicional (R4). Com um crop, `CaptureCompletionPolicy` escolhia `ShowTraditionalResult`: toast "Captura pronta" e `RestoreMainWindow()`, ou seja, o Modo Direto apresentava a janela principal (A1). A política estava correta para a entrada que recebia. O retry também ignorava a guarda de modo de `TryStartTraditionalCapture`, e o `MessageBox` bombeia mensagens: o modo pode ser salvo enquanto o diálogo está aberto.

## 84.2 Estado transacional verificado

- O modo pendente das Configurações (`_settingsPendingDirectMode`) afeta só o atalho tradicional: o pendente Direto o suspende (`CaptureHotkeyCoordinator.ApplyPendingMode`).
- Os atalhos diretos só são registrados ou liberados no startup e ao salvar (`ActivateSettings` → `DirectHotkeyApplier`). Eles seguem apenas o modo confirmado, e a closure do slot não tem guarda própria.

Regra do retry, a mesma de um gatilho novo da mesma ação:

| Confirmado | Pendente | Retry tradicional | Retry direto |
|---|---|---|---|
| Tradicional | Tradicional | permitido | descartado |
| Tradicional | Direto | descartado | descartado |
| Direto | Tradicional | descartado | permitido |
| Direto | Direto | descartado | permitido |

## 84.3 Implementação

- `CaptureRetryPolicy.Decide(failedAction, retryConfirmed, shuttingDown, committedDirectMode, pendingDirectMode)`, classe pura nova em `src/CapParse/UI/CaptureCompletion.cs`. Retorna a própria ação original (`DirectAction`) ou `null` quando o retry não deve começar (Cancelar, encerramento ou modo que não permite mais a ação).
  - Captura tradicional: reutiliza `HotkeyTransaction.TraditionalCaptureAllowed(committedDirectMode, pendingDirectMode)`.
  - Ação direta: considera apenas o modo confirmado, porque os atalhos diretos continuam registrados até o salvamento.
- `App.xaml.cs`, `catch` de `StartCapture`: depois do fechamento do `MessageBox`, consulta a política com `IsShuttingDown`, `CurrentSettings.DirectModeEnabled` e `_settingsPendingDirectMode` lidos naquele momento, e chama `StartCapture(retryAction)`.
- `CaptureCompletionPolicy` não foi alterada. O diálogo OK/Cancelar foi preservado (decisão do usuário: a falha continua modal; nada de toast nesta missão).

## 84.4 Comportamento corrigido

- R4: o retry preserva a ação original, inclusive após falhas consecutivas.
- A1: uma ação direta não pode ser convertida em captura tradicional durante o retry, então o retry não apresenta a `MainWindow` nem o toast "Captura pronta".
- S3: o retry tradicional é descartado quando o Modo Direto é salvo durante o diálogo.
- S4: o retry direto é descartado quando o Modo Tradicional é salvo durante o diálogo.
- Cancelar o diálogo e o encerramento do app impedem a nova tentativa.

## 84.5 Testes

- `tests/CapParse.Tests/CaptureRetryTests.cs`, 26 casos novos: retry tradicional; as três ações diretas preservadas, inclusive em cinco falhas seguidas; retry direto nunca resulta em `ShowTraditionalResult` (combinado com `CaptureCompletionPolicy`); as quatro combinações de modo confirmado × pendente; S3; S4; cancelamento e encerramento para todas as ações.
- Regressão: os testes foram rodados primeiro contra uma versão provisória da política que **reproduzia** o comportamento antigo (OK → `DirectAction.None`): 21 falhas e 5 aprovações (retry tradicional e cancelamento, que já funcionavam). Não foi uma execução dos testes contra o código antigo.
- Resultados: **1106/1106 Debug** e **1088/1088 Release** (+26 sobre §83.2). Build Debug sem avisos; Release só com o aviso preexistente xUnit2020.
- Classes excluídas, por registrarem hotkeys globais reais: `CapParse.Tests.GlobalHotkeyTests`, `CapParse.Tests.GlobalHotkeyStaleMessageTests` e `CapParse.Tests.HotkeyRecordingTests`. Nenhuma hotkey real foi registrada e o aplicativo não foi iniciado.

## 84.6 Limitações de validação

- **O caminho real de falha e retry não foi validado manualmente no Windows**: não há gatilho reproduzível conhecido para a falha de captura (§50, M16-4). Nenhum mecanismo artificial de injeção de falha foi introduzido (decisão do usuário).
- Os testes cobrem a política pura. A ligação em `App.xaml.cs` não tem teste automatizado, porque a suíte não instancia `App`; ela foi verificada pela revisão do diff.
- Validação manual de não regressão pendente: captura tradicional bem-sucedida; os três atalhos diretos sem apresentar a `MainWindow`; Esc nos dois modos.

## 84.7 Comportamento residual aceito

Não são bugs corrigidos; seguem a regra aprovada:
- Se um atalho direto for removido e salvo enquanto o diálogo de falha está aberto, o retry ainda pode executar a ação original uma vez, desde que o modo confirmado continue Direto.
- A política não verifica a suspensão durante a gravação de uma combinação (`HotkeyRecording`), como a guarda tradicional existente.
- Fora do escopo (S6, preexistente): durante o diálogo `_captureInFlight` já é falso, então outro atalho pode iniciar uma captura; o OK seguinte é descartado pela guarda de `StartCapture`.

---

# 85. beta.7 / M-REL2 — diagnóstico de restauração da instância (A2 não confirmado)

Missão só de diagnóstico, sobre `2ec95ac`. Nenhum arquivo de código ou teste foi alterado, e o app não foi iniciado. Investiga A2 (§83.3): "um sinal de restauração que chega antes da `MainWindow` é aceito, mas `RestoreMainWindow` não faz nada". **Resultado: A2 não confirmado**, e não "corrigido", porque nada mudou no código. A descrição de §83.3 fica como registro histórico; esta seção a substitui.

## 85.1 Diagnóstico

Feito por leitura do código e pela semântica do Dispatcher do WPF. Não houve prática com duas instâncias reais.

- `OnRestoreRequested` recebe o sinal numa thread do pool e usa `Dispatcher.BeginInvoke`, que só **enfileira** a operação para a thread da interface.
- `OnStartup` roda de forma síncrona na thread da UI e não devolve o controle ao Dispatcher antes de criar a `MainWindow`. Entre `StartRestoreListener()` e `_mainWindow = new MainWindow()` não há `MessageBox`, `ShowDialog`, `PushFrame` nem `await`. A busca cobriu `StartWithWindows`, `WindowsStartupManager`, `StartupRegistry`, `Themes`, `DirectActionRunner`, `CropImageSaver` e o construtor da `MainWindow`.
- O único laço de mensagens aninhado do startup é o aviso de atalho modal do lançamento manual, em `StartupSequence`, e ele vem depois, com a `MainWindow` já criada. A primeira execução abre com `Show()`, sem modal.
- Portanto, um pedido antecipado espera na fila do Dispatcher e é processado depois do fim do `OnStartup`, quando a `MainWindow` existe. Não foi encontrada condição de corrida que perca o pedido.

## 85.2 Mecanismo de sinalização

- Evento nomeado `<mutex>.Restore`, com reset automático, sem prefixo `Global\` (`Platform/InstanceRestoreChannel`). A espera usa `ThreadPool.RegisterWaitForSingleObject`.
- A segunda instância manual tenta o mutex e, sem ele, sinaliza o evento (`InstanceHandoff`): até 20 tentativas, com 100 ms de intervalo. A segunda instância automática sai em silêncio.
- Um sinal recebido antes do registro da espera não se perde: com reset automático, o evento continua sinalizado até ser consumido.
- O listener é criado logo depois do mutex. Se ele não puder ser criado, a segunda instância esgota as tentativas e mostra "Já existe uma instância do CapParse em execução.": é uma falha visível, não uma restauração perdida em silêncio.
- Vários sinais seguidos se fundem, e restaurar é idempotente. O aviso de atalho adiado (`--autostart`) é mostrado uma única vez, porque o campo é limpo antes do `MessageBox`.

## 85.3 Encerramento e modos

- O listener é o primeiro recurso liberado no encerramento (`StopRestoreListener` em `ExitApplication` e `OnExit`). Ele espera, por no máximo 1 s, um callback em andamento, que só enfileira.
- Operações já enfileiradas são descartadas quando `IsShuttingDown` indica encerramento.
- O mecanismo de restauração é o mesmo no Modo Tradicional e no Modo Direto. A restauração pedida explicitamente pelo usuário (segunda execução, como o duplo clique na bandeja) pode apresentar a `MainWindow` também no Modo Direto. Isso não altera a regra de que o resultado de uma captura direta não apresenta a janela.
- A diferença real é entre o lançamento manual e o `--autostart`: neste, a janela existe oculta e o pedido a mostra, junto com o aviso adiado, se houver.

## 85.4 Conclusão e decisão

- A2 classificado como **não confirmado**. Nenhuma mudança de código foi necessária nem autorizada.
- Não foram adicionados flag, fila própria nem mudança na ordem do startup. Mover o listener para depois da `MainWindow` foi descartado: aumentaria a janela em que a segunda instância não encontra o listener.
- O teste opcional de Dispatcher (sinal durante uma operação ocupada da thread da UI) não foi adicionado nesta missão. A cobertura disponível continua sendo a dos testes existentes de canal, handoff e ciclo de vida (`InstanceRestoreTests`, `StartupSequence`).
- O diagnóstico foi estático: a corrida não foi exercitada com duas instâncias reais.
- A garantia depende de não haver espera que bombeie mensagens entre `StartRestoreListener()` e a criação da `MainWindow`. Uma mudança futura nesse trecho precisa reavaliá-la.

## 85.5 Observações separadas (não resolvidas, fora de A2)

1. **Foco da janela.** A segunda instância não chama `AllowSetForegroundWindow`, e as regras de primeiro plano do Windows podem impedir que o `Activate()` da instância existente traga a janela à frente: em vez disso, ela só pisca na barra de tarefas. É uma hipótese não validada manualmente. Fica como candidata a missão de diagnóstico própria, não como correção de A2.
2. **Restauração durante uma captura.** O efeito de apresentar a `MainWindow` com os overlays de captura abertos não foi verificado.

## 85.6 Validação manual pendente

Nenhum destes cenários foi executado:
- segunda execução durante o startup de um lançamento manual;
- segunda execução logo depois de um startup com `--autostart`;
- restauração com a janela oculta, minimizada e com o aviso de atalho do startup aberto;
- repetição no Modo Tradicional e no Modo Direto;
- foco efetivo da janela restaurada e registro "restore requested by another launch" no `CAPPARSE_TRACE`.

---

# 86. beta.7 / M-REL3 — foco da janela restaurada por uma segunda execução

Implementado, revisado e **publicado em `origin/main`**: implementação em `f8a6a93849aaf4092a8f4ea342406f168bb61aab` (`fix: let the running instance take the foreground on a second launch`, pai `2431d0a`) e documentação em `c95f1487876396dfa4cb2eaa45bd83f89dc8166e` (`docs: document M-REL3 foreground handoff`), enviados com `git push origin main` (`2431d0a..c95f148`, sem force). Depois do push, `main` e `origin/main` estão sincronizados em `c95f148`. Sem tag, sem release, versão inalterada (`0.1.0-beta.5`). Trata a observação 1 de §85.5.

## 86.1 Problema

O caminho de restauração (§85.2) termina em `RestoreMainWindow`: desfaz a minimização e/ou mostra a janela e chama `Window.Activate()`, cujo retorno é ignorado. Pela documentação da Microsoft, `Activate()` segue as regras do `SetForegroundWindow`: um processo só define a janela em primeiro plano se, entre outras condições, for o processo em primeiro plano, tiver sido iniciado por ele ou tiver recebido o último evento de entrada. Quando a ativação é negada, o Windows pisca o botão na barra de tarefas.

Matriz observada manualmente pelo usuário **antes** da correção. A segunda execução foi iniciada por `Start-Process` no PowerShell e por atalho `.lnk` no Explorer. Os três primeiros comportamentos foram reproduzidos nos dois modos (Tradicional e Direto), com resultados idênticos; para o `--autostart`, o relato confirma que a janela aparece e ganha foco, sem detalhar o modo e a forma de lançamento usados.

| Estado da primeira instância | Resultado |
|---|---|
| `MainWindow` visível atrás de outro app | só pisca na barra de tarefas, sem foco |
| minimizada | restaura e ganha foco |
| oculta na bandeja | reabre e ganha foco |
| `--autostart`, janela nunca mostrada | abre e ganha foco |

O defeito ficou restrito à janela já visível em segundo plano. Por que restaurar ou mostrar ganha foco e só o `Activate()` não ganha não é explicado pela documentação; a correção não depende disso.

## 86.2 Diagnóstico

- Quem tem direito de foreground é a segunda execução (iniciada pelo usuário). Ela saía sem repassá-lo, e a instância, em segundo plano, não cumpre as regras sozinha.
- O mecanismo documentado para repassar o direito é `AllowSetForegroundWindow(pid)`, chamado por um processo que já pode definir o foreground. A permissão é perdida na próxima entrada do usuário não dirigida ao processo autorizado, ou quando outro processo chama `AllowSetForegroundWindow`. A documentação não diz se ela sobrevive à saída de quem concedeu. A validação manual (§86.6) foi favorável, mas não distingue se a ativação ocorreu antes ou depois da saída da segunda execução; a sobrevivência da permissão à saída continua sem confirmação.

## 86.3 Correção

- **`Platform/ForegroundHandoff.cs`** (novo):
  - `SelectRunningInstance` (pura): devolve o PID somente quando há **exatamente um** processo que não é o próprio e está na mesma sessão. Uma segunda concessão revogaria a primeira, e perfis isolados do Debug (outro nome de mutex) podem coexistir; com ambiguidade, nada é concedido.
  - `Grant` (pura): sem PID, não pergunta nada ao Windows; com PID, `Granted` ou `Denied`.
  - `GrantSafely`: executa a concessão sem nunca lançar; uma exceção inesperada vai para o callback de registro e devolve `null`, que não é nenhum dos três resultados.
  - `GrantToRunningInstance`: enumera `Process.GetProcessesByName(nome do próprio executável)`, descarta cada `Process` e chama `AllowSetForegroundWindow` (`user32.dll`). `InvalidOperationException` ou `Win32Exception` ao enumerar ou ler a sessão → `NoUniqueInstance`.
- **`Platform/InstanceHandoff.cs`**: `Resolve` ganhou o parâmetro opcional `Action? beforeSignal = null`, chamado imediatamente antes de cada `trySignal()`. Não há concessão na tentativa em que o mutex é obtido (`BecamePrimary`); tentativas anteriores, que sinalizaram sem resposta, já podem ter concedido. A decisão não muda.
- **`App.xaml.cs`**: `ResolveSecondLaunch` passa `GrantForegroundToRunningInstance`, que registra no `CAPPARSE_TRACE` existente `App: foreground grant granted | denied | no unique instance` ou `App: foreground grant failed unexpectedly (<tipo da exceção>)` (só o tipo, porque a mensagem poderia conter nomes de processo ou caminhos). A segunda execução automática sai antes e não concede nada.
- Sem alteração: `RestoreMainWindow`, `OnRestoreRequested`, o protocolo do canal, o mutex, captura, overlays, modos, retry, settings e autostart.
- Não usados, por contornarem as regras do Windows: `ASFW_ANY`, `AttachThreadInput`, `SetForegroundWindow` direto, `SendInput`/`keybd_event`, alternância de `Topmost`.

## 86.4 Fallback

Toda falha leva ao comportamento anterior (o botão pisca): segunda execução sem direito de foreground (`denied`), ausência ou ambiguidade de candidatos (`no unique instance`), exceção inesperada (registrada e tratada como sem concessão), permissão revogada antes do `Activate()`. Nenhum desses casos impede o sinal de restauração.

## 86.5 Testes automatizados

- `tests/CapParse.Tests/ForegroundHandoffTests.cs`, 25 casos: seleção do PID, exclusão do próprio processo, filtro de sessão, lista vazia, ambiguidade; concessão aceita, recusada e sem instância; `GrantSafely` com os três resultados normais e com exceção inesperada; ordem concessão → registro → sinal por tentativa; nenhuma concessão no caminho `BecamePrimary`; resultado de `Resolve` igual com e sem concessão, e com concessão que falha.
- Resultados (antes do commit): **1131/1131 Debug** e **1113/1113 Release** (+25 sobre §84.5). Único aviso: o xUnit2020 preexistente em `OcrCollectionGeneratorTests.cs:80`.
- O build Release normal falhou porque `bin\Release\CapParse.exe` estava em execução; os testes Release foram compilados e executados em `tests/CapParse.Tests/bin/ReleaseAlt/net8.0-windows` (ignorado pelo Git). Uma execução intermediária com `--no-build` rodou binários antigos e foi descartada. Outra, compilada numa pasta temporária fora do repositório, teve 80 falhas de ambiente (os testes não encontraram `src/` nem `TestData`, que localizam subindo a partir da pasta de saída) e também foi descartada. Nenhuma das duas conta como execução válida da suíte.
- Classes excluídas, por registrarem hotkeys globais reais: `GlobalHotkeyTests`, `GlobalHotkeyStaleMessageTests` e `HotkeyRecordingTests`.
- Os testes cobrem só as partes puras. O `AllowSetForegroundWindow` real e a enumeração de processos não são exercitados, e nenhum teste depende do foco real do desktop.

## 86.6 Validação manual

Relato do usuário, em 2026-12-08, depois da correção: **todos os cenários testados apresentaram o comportamento esperado.** A lista exata de cenários, formas de lançamento e build usados nessa rodada não foi registrada aqui, nem as linhas de trace observadas. O agente não executou o aplicativo.

## 86.7 Limitações

- A Microsoft avisa que a ativação pode ser negada mesmo cumprindo as regras; nenhuma solução legítima garante o foco em todos os casos.
- A permissão pode ser revogada por uma entrada do usuário, ou por outro processo, entre a concessão e o `Activate()`.
- Com mais de um `CapParse.exe` na sessão, não há concessão.
- A enumeração de processos roda a cada tentativa de sinal (no máximo 20, no caso sem resposta), e cada uma grava uma linha no trace quando ele está ativo.
- A restauração durante uma captura (§85.5, item 2) continua fora do escopo e sem alteração.

---

# 87. beta.7 / M-REL4 — texto OCR desatualizado depois de uma ação do Modo Direto (A3)

Implementado, testado, validado manualmente pelo usuário (cenários A–D) e commitado em `77262b9d90b084364c0bc276d5c2475fb79aa368` (`fix: drop the previous OCR text when a direct action replaces the image`, pai `bfaf2b3`). Esta documentação foi commitada em seguida, num commit separado. Sem tag, sem release, versão inalterada (`0.1.0-beta.5`). Trata A3 (§83.3).

**Identificação da etapa.** A correção foi implementada, testada e validada manualmente na missão do A3; "M-REL4" identifica a etapa de conclusão documental e publicação dessa correção. As referências a "M-REL4" nesta seção e nas anotações de §83 apontam para esse conjunto.

**Publicação.** Implementação em `77262b9d90b084364c0bc276d5c2475fb79aa368` e documentação em `b0aa8787c055586fcf3fbe5cbb064000beda1ac4` (`docs: record A3 stale OCR state fix`, pai `77262b9`), ambos publicados em `origin/main` com `git push origin main` (`bfaf2b3..b0aa878`, sem force). Depois desse push, `main` = `origin/main` = `b0aa878`. Este registro de publicação foi acrescentado num commit documental posterior.

## 87.1 Problema

Depois que um crop novo substituía a imagem, o texto OCR da captura anterior podia continuar visível e copiável na janela principal. Acontecia com as ações do Modo Direto que não reconhecem texto, "Copiar imagem" e "Salvar imagem": a janela seguia mostrando o texto antigo, "Copiar texto" copiava esse texto, e os botões de imagem já agiam sobre o crop novo.

## 87.2 Causa

A janela apresenta dois estados distintos do `App`: a imagem vem de `_lastCapture` (`LastCapture`), e o texto, a fase e o "Copiar texto" vêm de `_ocrState` (`OcrRunState`). No callback de conclusão da sessão em `App.StartCapture`, um crop novo substituía `_lastCapture` e zerava `_lastOcrResult`, mas não mexia em `_ocrState`, que só muda quando uma execução de OCR começa (`BeginRun`). A captura tradicional e "OCR + copiar texto" iniciam uma execução logo em seguida, por isso ficavam coerentes; as ações só de imagem não iniciam, e nada era publicado à janela.

Consequência adicional pela leitura do código: um OCR anterior ainda em execução podia concluir depois e gravar, como resultado atual, o texto da imagem já substituída.

## 87.3 Correção

- **`OCR/OcrRunState.cs`**: novo `Reset()`. Volta a fase para `Idle`, descarta o texto e incrementa o id de execução, de modo que uma execução ainda em andamento fica obsoleta: `CompleteRun` e `FailRun` com o id dela devolvem `false` e não alteram o estado.
- **`App.xaml.cs`**, callback de conclusão em `StartCapture`: quando `_lastCapture.Complete` aceita um crop novo, chama `_ocrState.Reset()` e publica o estado (`PublishOcrState()`), exceto durante o encerramento, como no caminho de falha de `RunRecognitionAsync`.
- O OCR anterior não é cancelado: ele apenas não pode mais alterar o estado nem gravar histórico. O cancelamento e o descarte do crop durante o OCR continuam sendo assunto do R5, que segue aberto.
- Na captura tradicional e em "OCR + copiar texto", a execução nova começa logo depois do `Reset`, no mesmo callback; a única diferença é uma publicação a mais, imediatamente substituída pela fase `Processing`.
- Sem alteração: `LastCapture`, captura, retry (§84), troca de foco (§86), modos, histórico e textos da interface.

## 87.4 Comportamento esperado

Depois de "Copiar imagem" ou "Salvar imagem" no Modo Direto, a janela principal mostra "Ainda não há resultado." (`ResultStatus.Idle`), o texto anterior é descartado, "Copiar texto" fica desabilitado, e "Copiar imagem" e "Salvar imagem" agem sobre o crop novo. O histórico da sessão não muda. A frase reaproveita a mensagem existente da fase `Idle`; uma frase própria para "imagem sem reconhecimento" seria decisão de produto, não tomada nesta missão.

## 87.5 Testes automatizados

- `tests/CapParse.Tests/OcrRunStateTests.cs`, 3 casos novos:
  - `Reset_AfterSucceededRun_DropsTextAndCopy`: depois de um resultado com texto, `Reset` deixa a fase `Idle`, sem texto e sem cópia;
  - `Reset_InvalidatesARunInFlight`: uma execução iniciada antes do `Reset` não consegue mais concluir nem falhar o estado;
  - `BeginRun_AfterReset_CompletesNormally`: uma execução nova depois do `Reset` conclui normalmente.
- Antes da correção os testes não compilavam (`CS1061`: o método não existia).
- Resultados: `OcrRunStateTests` **13/13**; suíte **1134/1134 Debug** e **1116/1116 Release** (+3 sobre §86.5). O Release foi compilado normalmente em `bin/Release`.
- Classes excluídas, por registrarem hotkeys globais reais: `GlobalHotkeyTests`, `GlobalHotkeyStaleMessageTests` e `HotkeyRecordingTests`.

## 87.6 Validação manual

Executada pelo usuário no build Debug com perfil isolado (marcador `CapParse.isolated`, sem tocar no `settings.json` real nem no Registro), depois da correção. O agente não executou o aplicativo.

| Cenário | Resultado |
|---|---|
| A — captura tradicional com texto; texto exibido e "Copiar texto" funcionando | aprovado |
| B — Modo Direto, "Copiar imagem" depois de um texto exibido; janela sem o texto antigo, "Ainda não há resultado.", "Copiar texto" desabilitado, "Copiar imagem" com o crop novo | aprovado |
| C — o mesmo com "Salvar imagem"; arquivo salvo com o crop novo | aprovado |
| D — Modo Direto, "OCR + copiar texto"; texto novo exibido e copiável | aprovado |
| E — OCR anterior ainda em execução quando uma ação só de imagem substitui o crop | **não reproduzido; não validado manualmente** |

## 87.7 Limitações

- A suíte não instancia `App`, então a chamada em `App.StartCapture` não tem teste automatizado de integração; os testes cobrem diretamente `OcrRunState`. A ligação foi verificada pela revisão do diff e pela validação manual A–D.
- O cenário E só é coberto pelo teste `Reset_InvalidatesARunInFlight`. Nenhum mecanismo para forçar lentidão do OCR foi introduzido.
- O comentário de `OcrPhase.Idle` no código ("No capture has produced a result yet") não menciona que a fase também volta depois de um `Reset`; não foi alterado nesta missão.

# 88. beta.7 / M-REL5 — aviso de atalho adiado dentro do callback de captura (A4 não confirmado como defeito)

Missão só de diagnóstico, sobre `d4d4ec7`. Nenhum arquivo de código ou teste foi alterado, e o app não foi iniciado. Investiga a observação de §83.3 (aqui chamada A4): "com um aviso de atalho adiado (lançamento por `--autostart`), `RestoreMainWindow` mostra uma `MessageBox` modal dentro do callback de conclusão da captura, quando `_captureInFlight` já é falso (reentrância possível)". **Resultado (diagnóstico estático): reentrância possível pela leitura do código, mas defeito não confirmado: não foi encontrado estado inconsistente nem ação duplicada. Nada foi exercitado em execução real.** Nada foi "corrigido".

## 88.1 Onde o aviso é acionado

- `ShowStartupWarning` (`App.xaml.cs`): num lançamento por `--autostart` (`_launch.ShowWarningsNow` falso), o aviso de atalho do startup não é mostrado; fica em `_deferredStartupWarning`.
- `RestoreMainWindow` mostra esse aviso uma única vez: limpa o campo **antes** de `MessageBox.Show(_mainWindow, …)`, e a chamada é a última instrução do método.
- `RestoreMainWindow` é chamado pela bandeja (abrir, duplo clique), pelo pedido de restauração de uma segunda execução (§85) e pelo callback de conclusão da captura tradicional. Só este último está dentro do fluxo de captura.

## 88.2 Sequência do fluxo (leitura do código)

1. `StartCapture(action)`: guarda `_captureInFlight || IsShuttingDown`; `_captureInFlight = true`; captura GDI; `await FrozenOverlaySession.CreateAsync(...)`; depois, `_overlaySession = session.Closed ? null : session`.
2. Seleção: `MonitorOverlayWindow.OnMouseLeftUp` libera a captura do mouse (`Mouse.Capture(null)`) e chama `EndDrag` → `Close` → `CloseCore`. `BeginDrag`/`EndDrag` são ignorados enquanto a sessão não está construída, e um `Esc` adiado não produz seleção: um crop só existe depois da construção, quando a continuação de `StartCapture` já rodou.
3. `CloseCore`: marca `_closed`, fecha todas as janelas de overlay, recorta, descarta a captura e **por último** chama o callback. A sessão está totalmente desmontada antes do callback.
4. Callback (`App.StartCapture`): `_overlaySession = null`; `_captureInFlight = false`; `LastCapture.Complete` + `OcrRunState.Reset()` + `PublishOcrState()` (M-REL4); `CaptureCompletionPolicy.Decide`.
5. `ShowTraditionalResult`: `RecognizeCropAsync` (o OCR começa e devolve o controle no primeiro `await`), `ShowConfirmation`, `RestoreMainWindow` → `Show`/`Activate` → `MessageBox` modal com o aviso adiado. Depois que o modal fecha, só resta o `break` do `switch` e o retorno de `CloseCore`, `EndDrag` e `OnMouseLeftUp`: nenhum estado é lido nem escrito.

## 88.3 Reentrância durante o modal

- [Código + semântica do Win32] O laço de mensagens do `MessageBox` despacha as mensagens de todas as janelas da thread da UI. Só a `MainWindow` (dona) fica desabilitada: `WM_HOTKEY` (janela oculta do `GlobalHotkey`), o menu da bandeja e as operações do Dispatcher continuam sendo processados. Como `_captureInFlight` já é falso, **uma segunda captura pode começar com o aviso aberto**. Não foi exercitado em execução real.
- Essa segunda captura é a mesma que a guarda já permite logo depois de qualquer captura concluída: a guarda cobre só a tentativa de captura (construção e overlays), não o OCR nem a apresentação. O OCR anterior é cancelado e superado pelo `runId`, como em qualquer captura nova durante um OCR (R5 continua aberto e não é específico deste caso).
- O aviso não se repete: o campo já foi limpo, e o `RestoreMainWindow` da segunda captura só mostra e ativa a janela.
- Não há código do primeiro callback depois do modal, e a primeira chamada de `StartCapture` já terminou (passo 2): a segunda sessão não pode ter `_overlaySession` sobrescrito pela primeira.
- "Sair" durante o modal chama `Shutdown()`, que fecha a `MainWindow`, dona do aviso; pela leitura do código o modal termina e o encerramento segue as guardas de `IsShuttingDown`. A Missão 08 (cenário 1) validou esse mecanismo para o aviso do startup em lançamento manual; o caso do aviso dentro do callback de captura depois de `--autostart` não foi validado (cenário 3 de §88.6).
- Efeito residual provável, sem impacto de estado e não observado: a imagem congelada da segunda captura pode incluir o aviso aberto (e eventualmente o toast, R9).

## 88.4 Modos

- **Tradicional:** é o único caminho em que o aviso aparece dentro do callback de captura, e apenas na primeira captura com crop depois de um `--autostart` com aviso pendente que ainda não foi mostrado pela bandeja ou por uma segunda execução.
- **Direto:** `CaptureCompletion.RunDirectAction` nunca chama `RestoreMainWindow`, então o modal nunca está dentro do callback de uma captura direta. O aviso adiado só aparece pelas rotas da bandeja e da restauração, fora da captura.
- **Sem aviso adiado** (lançamento manual, ou nenhum atalho ocupado no startup): a hipótese não se aplica; `RestoreMainWindow` não abre modal.
- **Seleção cancelada ou vazia:** o callback não apresenta a janela, então não há modal.

## 88.5 Conclusão e decisão

- A4 classificado como **não confirmado como defeito**: a reentrância descrita em §83.3 é possível pela leitura do código (não exercitada), mas leva ao mesmo estado de uma captura iniciada logo depois de outra, que já é suportado.
- Nenhuma mudança de código; nenhum teste novo (a suíte não instancia `App`, e a lógica envolvida não tem parte pura nova a testar). A suíte não foi executada nesta missão, porque nada no código mudou.
- Continua como **débito de produto**, não de confiabilidade (§83.5): o aviso de atalho do `--autostart` aparece na primeira captura tradicional, sobre o resultado. Mudar quando ou como ele aparece é decisão de produto.
- O retry de falha de captura (S6, §84.7) tem a mesma forma (modal com `_captureInFlight` falso) e continua fora do escopo.
- A garantia depende de o aviso continuar sendo a última instrução de `RestoreMainWindow` e de nada no callback ser executado depois dele. Uma mudança futura nesses trechos precisa reavaliá-la.

## 88.6 Validação manual pendente

Nenhuma foi feita nesta missão. Cenários possíveis, com perfil isolado e a combinação de captura ocupada por outro processo no startup:

1. Lançar com `--autostart`; fazer a primeira captura tradicional com crop: a janela aparece com "Reconhecendo…" e o aviso de atalho uma única vez.
2. Com o aviso aberto, disparar outra captura pelo "Capturar" da bandeja (a combinação ocupada não chega ao CapParse): a captura deve funcionar, sem segundo aviso; o resultado final é o da segunda captura.
3. Com o aviso aberto, escolher "Sair" na bandeja: o aviso fecha e o processo termina.
4. No Modo Direto, lançar com `--autostart` e executar uma ação direta: nenhum aviso nem janela; o aviso só aparece ao abrir a janela pela bandeja.

# 89. beta.7 / M-REL6 — terminador NUL do buffer `CF_UNICODETEXT` (R6)

Implementado e testado automaticamente sobre `3ffd34e`; **não commitado** quando esta seção foi escrita. Sem tag, sem release, versão inalterada (`0.1.0-beta.5`). Trata R6 (`CLAUDE.md` §11; primeiro item da sequência proposta em §12). Validado manualmente pelo usuário em 2026-12-14, nos dois cenários de §89.6.

## 89.1 Problema

`Win32TextClipboard.WriteUtf16Text` alocava o bloco do `CF_UNICODETEXT` com `GlobalAlloc(GmemMoveable, (text.Length + 1) * 2)` e copiava apenas os caracteres do texto. O comentário afirmava que o `GlobalAlloc` zerava o bloco, mas `GmemMoveable` (`0x0002`) não inclui `GMEM_ZEROINIT`, e nenhum outro ponto da classe escrevia o terminador. Os 2 bytes finais ficavam com o conteúdo anterior da memória, e um leitor do clipboard podia ler além do texto.

## 89.2 Confirmação

Confirmado pela leitura do código e por teste: com o preenchimento antigo (só os caracteres) e um buffer pré-preenchido com `0xFF`, os quatro casos do teste novo falharam com `Expected: 0, Actual: -1` no terminador (`0xFFFF`).

## 89.3 Correção

- **`src/CapParse/UI/Win32TextClipboard.cs`**: o preenchimento do bloco travado foi extraído para `internal static WriteNulTerminatedUtf16(text, destination)`, no mesmo padrão de `ShouldRetryOpen` e `ResolveCallingThreadWindow`. Ele copia os caracteres e escreve o terminador explicitamente com `Marshal.WriteInt16(destination, chars.Length * 2, 0)`.
- O comentário incorreto sobre o `GlobalAlloc` zerar o bloco foi removido.
- Escrita explícita em vez de `GMEM_ZEROINIT`: a garantia fica no próprio código, não depende de uma flag de alocação e pode ser testada sem o clipboard real.
- Fluxo preservado: abertura com retry, `EmptyClipboard`, `GlobalAlloc(GmemMoveable)`, `GlobalLock`, preenchimento, `GlobalUnlock`, `SetClipboardData` e a liberação do bloco nas falhas de `GlobalLock` e `SetClipboardData`. A classe e sua arquitetura não mudaram (decisão de `CLAUDE.md` §5).

## 89.4 Testes automatizados

- `tests/CapParse.Tests/OcrTextCopierWriterTests.cs`: `WriteNulTerminatedUtf16_DirtyBuffer_WritesTheTextAndTheTrailingNul`, com quatro casos: texto comum, um caractere, texto vazio e texto com CRLF, acentos e emoji (par substituto).
- O teste usa memória não gerenciada própria (`Marshal.AllocHGlobal`) pré-preenchida com `0xFF` e confere o texto, o terminador e a leitura até o primeiro NUL. Nenhum clipboard real é usado, e nenhum gancho foi adicionado ao código de produção.
- Os quatro casos falharam antes da correção (§89.2) e passaram depois.
- Resultados: **1138/1138 Debug** e **1120/1120 Release** (+4 sobre §87.5). Build Debug: 0 avisos reportados e 0 erros, provavelmente por compilação incremental (não foi feita uma compilação limpa). Build Release: 1 aviso e 0 erros; o aviso é o `xUnit2020` em `OcrCollectionGeneratorTests.cs:80`, arquivo não alterado.
- Classes excluídas, por registrarem hotkeys globais reais: `GlobalHotkeyTests`, `GlobalHotkeyStaleMessageTests` e `HotkeyRecordingTests`.

## 89.5 Limitações

- A chamada real a `SetClipboardData` com o buffer corrigido não tem teste automatizado; exigiria o clipboard real.
- O agente não executou o aplicativo; o comportamento real foi verificado só pela validação manual do usuário (§89.6), que não substitui um teste automatizado.
- R1-A, R1-B e R5 não foram tocados e continuam abertos.
- Revisão independente (M-REL6-R): aprovada com ressalvas. Observações mantidas sem alteração: uma exceção durante o preenchimento não liberaria o bloco (forma preexistente, igual à do `Marshal.Copy` anterior, sem caminho realista com ponteiro e tamanho válidos); o teste cobre o método extraído, não a chamada em `WriteUtf16Text`, conferida pela revisão do diff e pela validação manual.

## 89.6 Validação manual

Executada pelo usuário em 2026-12-14, depois da correção. O agente não executou o aplicativo.

| Cenário | Resultado |
|---|---|
| 1 — Modo Tradicional: copiar o texto pela janela de resultado e colar em outro aplicativo; o texto chega inteiro, sem caracteres a mais no fim | aprovado |
| 2 — Modo Direto: "OCR + copiar texto" e colar em outro aplicativo; o mesmo resultado | aprovado |

# 90. beta.7 / M-BETA7-R1A — import inexistente no diagnóstico do clipboard (R1-A)

Implementado e testado automaticamente sobre `32d966e`; **não commitado** quando esta seção foi escrita. Sem tag, sem release, versão inalterada (`0.1.0-beta.5`). Trata R1-A (`CLAUDE.md` §11, achado R1 das Missões 01 e 02; segundo item da sequência proposta em §12, depois da R6). R1-B e R5 ficaram fora. Validado manualmente pelo usuário em 2026-12-14, nos dois cenários de regressão de §90.7; revisão independente em §90.6.

## 90.1 Definição registrada

O único registro de R1 no repositório é a tabela de achados do `CLAUDE.md` §11: "`Win32TextClipboard`: P/Invoke `GetOpenClipboard` inexistente (A) e retry condicionado a uma espera que `OpenClipboard` não faz (B)", estado "Aberto (reproduzido)". O relatório original das Missões 01 e 02 não está neste repositório e não foi consultado. R1-A é a parte (A); a parte (B) é a R1-B.

## 90.2 Diagnóstico

- `Win32TextClipboard` declarava `[DllImport("user32.dll")] GetOpenClipboard()`. O `user32.dll` não exporta essa função; a API documentada é `GetOpenClipboardWindow`, que devolve a janela que está com o clipboard aberto. O import foi introduzido em `632c671` como diagnóstico do trace (§76.3).
- Um P/Invoke só é resolvido na primeira chamada. A chamada ficava dentro da string interpolada do `Trace`, no laço de abertura de `WriteUtf16Text`, e a string é montada **mesmo com o trace desligado**.
- Consequência, pela leitura do código: na primeira falha de `OpenClipboard`, a montagem da mensagem lançava `EntryPointNotFoundException` antes de `ShouldRetryOpen`. A falha do clipboard (`ExternalException` com o erro Win32) era substituída por essa exceção, a decisão de retry nunca rodava, e a linha de diagnóstico nunca chegava ao trace.
- Efeito visível: o `OcrTextCopier` captura qualquer exceção e mostra a mesma mensagem de falha ("A área de transferência pode estar em uso…"), então a interface não mudava. O que se perdia era a nova tentativa prevista para uma falha lenta e o registro do erro Win32 no trace (que mostrava a `EntryPointNotFoundException`).
- Reproduzido por teste (§90.5): `Marshal.Prelink` falhou só para `GetOpenClipboard` entre todos os imports da classe.

## 90.3 Correção

- **`src/CapParse/UI/Win32TextClipboard.cs`**: o import inexistente foi substituído por `GetOpenClipboardWindow` e `GetWindowThreadProcessId` (ambos exportados pelo `user32.dll`). O novo método privado `DescribeClipboardOpener()` devolve "window 0x… (pid N)" ou "no window", e é ele que entra na linha do trace. Se a janela for destruída entre as duas chamadas, `GetWindowThreadProcessId` devolve 0 e o texto diz "pid unknown" (ajuste feito na revisão independente, §90.6).
- O diagnóstico mantém a intenção original (identificar o processo que está com o clipboard aberto), agora pela janela. Quando quem abriu não usou janela, ou o clipboard já não está aberto, nenhum processo pode ser nomeado: o texto diz "no window" e não infere "dono morto".
- Os comentários que atribuíam a `GetOpenClipboard` um significado (PID do dono vivo; 0 como assinatura de dono morto) foram corrigidos. Um comentário novo registra que a mensagem é montada com o trace desligado e por isso não pode lançar.
- Sem alteração: a política de abertura (`ShouldRetryOpen`, `FastFailLimitMilliseconds`, `MaxOpenAttempts`), a leitura do erro Win32 (continua imediatamente depois do `OpenClipboard`, antes do diagnóstico), o preenchimento do buffer (§89) e a posse do bloco.

## 90.4 Relação com R1-B e R5

- Com a R1-A corrigida, uma abertura que falha chega de fato a `ShouldRetryOpen`. A política dessa função é o assunto da R1-B: ela só repete falhas com erro 5 ou 1418 que demoraram pelo menos 100 ms, e o registro da R1 diz que `OpenClipboard` não faz a espera em que essa condição se apoia. Na contenção comum, que falha logo, continua não havendo nova tentativa. A R1-B segue aberta e depende da decisão do usuário sobre uma espera de até cerca de 300 ms na UI (`CLAUDE.md` §12).
- A R5 (núcleo de OCR) não tem relação de código com esta correção.

## 90.5 Testes automatizados

- `tests/CapParse.Tests/OcrTextCopierWriterTests.cs`: `EveryWin32Import_BindsToAnExistingExport`. Ele percorre os métodos `[DllImport]` de `Win32TextClipboard` por reflexão e chama `Marshal.Prelink` em cada um, o que resolve o export sem chamar a função: nenhum clipboard é tocado. Exige pelo menos um import (não passa vazio) e lista os que não resolvem.
- Antes da correção: falhou com `Collection: ["GetOpenClipboard"]`. Depois: passou. A classe `OcrTextCopierWriterTests` passou inteira (16/16).
- Resultados: **1139/1139 Debug** e **1121/1121 Release** (+1 sobre §89.4). Build Release: 1 aviso e 0 erros, o `xUnit2020` em `OcrCollectionGeneratorTests.cs:80` (arquivo não alterado). Build Debug: 0 avisos reportados, por compilação incremental; o mesmo `xUnit2020` apareceu na compilação Debug feita na rodada filtrada que reproduziu a falha. Depois do ajuste da revisão (§90.6), as duas configurações foram recompiladas e testadas de novo: `OcrTextCopierWriterTests` 16/16, **1139/1139 Debug** e **1121/1121 Release**, com 0 avisos reportados nos dois builds, porque o projeto de testes não foi recompilado (a mudança foi num método privado).
- Classes excluídas, por registrarem hotkeys globais reais: `GlobalHotkeyTests`, `GlobalHotkeyStaleMessageTests` e `HotkeyRecordingTests`.

## 90.6 Limitações

- O teste prova que todos os imports resolvem; não exercita uma falha real de `OpenClipboard`, que exigiria o clipboard real travado por outro processo.
- `DescribeClipboardOpener` não tem teste próprio: só lê o estado do clipboard, e o resultado depende do desktop.
- O agente não executou o aplicativo; o comportamento real foi verificado só pela validação manual do usuário (§90.7), que não exercita uma falha de abertura.
- Revisão independente (M-BETA7-R1A-R): aprovada com ressalvas. Confirmou as declarações (DLL, entry points, tipos, sem `SetLastError` nos imports de diagnóstico, de modo que o erro Win32 lido antes não é afetado), que a mensagem não pode lançar, que o erro Win32 é lido antes do diagnóstico, que `ShouldRetryOpen` passa a receber a falha original, que a R1-B não foi antecipada e que o preenchimento da R6 não mudou. Ajuste feito: o retorno 0 de `GetWindowThreadProcessId` passou a ser tratado ("pid unknown") em vez de mostrar um PID 0. Ressalvas mantidas: o comentário do laço ainda associa falha rápida a "dono morto", inferência que pertence à R1-B; e a falha real de abertura continua sem teste automatizado.

## 90.7 Validação manual

Executada pelo usuário em 2026-12-14, no build Debug. O agente não executou o aplicativo.

| Cenário | Resultado |
|---|---|
| 1 — Modo Tradicional: copiar o texto pela janela de resultado e colar em outro aplicativo | aprovado |
| 2 — Modo Direto: "OCR + copiar texto" e colar em outro aplicativo | aprovado |
| Opcional — com `CAPPARSE_TRACE` e um programa mantendo o clipboard aberto: falha com a mensagem habitual e trace "open attempt 1 failed … clipboard open by …", sem `EntryPointNotFoundException` | **não executado** |
