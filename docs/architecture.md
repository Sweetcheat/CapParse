# CapParse — Architecture

## 1. Objetivo

Este documento define a arquitetura técnica do CapParse V0.1.

A arquitetura deve ser:

- simples;
- pequena;
- testável;
- adequada para Windows;
- preparada para evolução futura;
- sem abstrações desnecessárias;
- sem dependências ou componentes que não sejam necessários para o escopo atual.

O objetivo não é criar uma arquitetura genérica para todas as plataformas ou todos os recursos futuros.

O objetivo é criar uma base sólida para o V0.1 sem dificultar sua evolução posterior.

---

# 2. Stack

## Aplicação

- C#
- .NET 8
- WPF
- Windows 10 19041+
- Windows 11 como plataforma principal de referência

## Captura

- WPF para interface e overlays
- Win32 interop quando necessário
- GDI `BitBlt` para captura inicial
- PerMonitorV2 para DPI
- múltiplas janelas de overlay, uma por monitor

## OCR

- RapidOcrNet
- PP-OCRv6 Small
- ONNX Runtime
- execução local na CPU no V0.1

## Testes

- xUnit

## Persistência

A única persistência do V0.1 é a de configurações: as configurações da aplicação (atalho de captura, modo e preferências) são gravadas em `%LOCALAPPDATA%\CapParse\settings.json` (implementado no M13, estendido no V0.3 — ver §29). Não há persistência de resultados, histórico ou imagens capturadas.

---

# 3. Estrutura da solução

A solução inicialmente deve conter somente dois projetos:

```text
CapParse.sln

src/
└── CapParse/

tests/
└── CapParse.Tests/
```

Não criar projetos adicionais sem uma necessidade concreta.

Não criar uma arquitetura com múltiplas bibliotecas, serviços ou assemblies apenas para separar responsabilidades conceitualmente.

Se uma responsabilidade puder permanecer dentro do projeto principal sem prejudicar testes ou manutenção, ela deve permanecer no projeto principal.

---

# 4. Organização interna

Dentro do projeto principal, organizar o código por responsabilidade:

```text
CapParse/
├── Capture/
├── OCR/
├── Actions/
├── UI/
├── Platform/
└── Configuration/
```

Essa organização é lógica e não significa que cada pasta precise possuir dezenas de classes.

Criar somente os arquivos necessários para o milestone atual.

---

# 5. Fluxo principal

O fluxo do V0.1 é:

```text
Modo Tradicional:
  Global Hotkey  ─────────┐
                          ├──► StartCapture()  (ponto de entrada guardado pelo modo, §22)
  Tray Menu (Capturar)  ──┘

Modo Direto (V0.3):
  Hotkeys diretos (3 combinações configuradas, §22) ──► StartCapture(action)
      │
      ▼
Freeze Desktop
      │
      ▼
Capture Monitor Images
      │
      ▼
Show Overlay
      │
      ▼
User Selects Region
      │
      ├── ESC ──► Cancel
      │
      ▼
Crop Selected Region
      │
      ├── Modo Tradicional:
      │       ▼
      │   Processing / Loading
      │       ▼
      │   OCR Engine
      │       ▼
      │   OcrResult
      │       ▼
      │   Result view (main window)
      │       │
      │       ├── Generate Text (recognized text + Copiar texto)
      │       │       ▼
      │       │   Text on clipboard
      │       │
      │       ├── Copy Image
      │       │       ▼
      │       │   Clipboard (in-memory DIB, DPI-tagged)
      │       │
      │       └── Save Image
      │               ▼
      │           Save Dialog
      │               ▼
      │           PNG file (DPI-tagged)
      │
      └── Modo Direto (V0.3): a ação do slot dispara imediatamente,
              sem interação com a janela de resultado:

              CopyImage  → clipboard (in-memory DIB, DPI-tagged)
              CopyText   → OCR local (mesmo núcleo do fluxo tradicional)
                           → texto no clipboard
              SaveImage  → política de salvamento das configurações:
                           Manual (diálogo) ou Automático (pasta,
                           nome único, nunca sobrescreve)

              feedback: confirmação própria do app (toast, única apresentação)
                           + tooltip da bandeja com o último resultado
                           (consulta posterior)
```

O fluxo deve ser explícito.

Evitar eventos encadeados e lógica espalhada entre diversas janelas.

As duas famílias de gatilhos compartilcam o mesmo núcleo: a captura é uma
única implementação (`StartCapture`), o OCR direto usa o mesmo núcleo de
reconhecimento do fluxo tradicional (estado de execução e histórico
compartilhados — não existe segundo pipeline de OCR), e os serviços de
cópia/salvamento são os mesmos que os botões da janela de resultado usam.
No Modo Direto os gatilhos tradicionais (hotkey e item da bandeja) ficam
inativos: o registro do hotkey tradicional é desfeito e o ponto de
entrada guardado (§22) recusa a captura, em qualquer origem do gatilho.

---

# 6. Capture

## 6.1 Responsabilidade

O sistema de captura é responsável por:

- identificar os monitores;
- capturar o desktop;
- lidar com coordenadas do desktop virtual;
- criar os overlays;
- permitir a seleção retangular;
- converter a seleção em coordenadas físicas;
- produzir uma imagem final da região selecionada.

O sistema de captura não deve conhecer detalhes do OCR.

Ele apenas produz uma imagem.

---

# 7. Freeze-frame

O CapParse V0.1 deve utilizar captura congelada.

Não utilizar um overlay transparente que permita visualizar o desktop em tempo real.

O fluxo é:

1. capturar os monitores;
2. armazenar as imagens em memória;
3. exibir as imagens capturadas;
4. aplicar o escurecimento;
5. permitir a seleção sobre a imagem congelada.

Isso garante:

- seleção estável;
- comportamento previsível;
- ausência de mudanças no conteúdo durante a seleção;
- independência do conteúdo atual da tela.

---

# 8. Multi-monitor

O sistema deve suportar:

- múltiplos monitores;
- resoluções diferentes;
- DPI diferente;
- orientação diferente;
- monitores posicionados em qualquer lado;
- coordenadas negativas no desktop virtual.

O desktop virtual deve ser tratado como um espaço de coordenadas único.

Exemplo conceitual:

```text
        Monitor 1
     ┌──────────────┐
     │              │
     │              │
─────┴──────────────┴───────────────
     Monitor 2
     ┌─────────────────────────────┐
     │                             │
     │                             │
     └─────────────────────────────┘
```

Não assumir que o monitor principal está em `(0,0)`.

Não assumir que todos os monitores possuem a mesma escala.

---

# 9. Overlay

O padrão inicial deve ser:

**uma janela WPF de overlay por monitor.**

Cada overlay:

- cobre completamente o monitor;
- exibe a imagem congelada correspondente;
- possui o efeito de dim;
- recebe interação do mouse;
- participa da seleção;
- pode ser fechado sem deixar janelas residuais.

Os overlays devem ser coordenados por um componente central de captura.

A lógica de seleção não deve ser duplicada de forma independente em cada janela.

---

# 10. Seleção

O usuário deve conseguir:

1. pressionar o botão esquerdo;
2. arrastar;
3. visualizar o retângulo de seleção;
4. soltar o botão;
5. confirmar a região.

A seleção deve ser convertida para coordenadas físicas da imagem capturada.

Uma seleção inválida deve ser ignorada.

Exemplos:

- largura zero;
- altura zero;
- região fora da imagem;
- coordenadas inválidas.

Pressionar `ESC` cancela a captura.

---

# 11. Imagem capturada

O resultado da captura deve ser mantido em memória.

O sistema não deve salvar automaticamente a captura no disco.

A imagem capturada deve poder ser utilizada por:

- OCR;
- Copy Image;
- Save Image;
- futuras ações.

O formato interno pode ser escolhido de acordo com o componente utilizado, mas a representação deve permitir conversão confiável para os consumidores.

Não criar um sistema genérico de gerenciamento de imagens no V0.1.

---

# 12. OCR

## 12.1 Abstração

O OCR deve possuir uma abstração mínima:

```csharp
public interface IOcrEngine
{
    Task<OcrResult> RecognizeAsync(
        ImageData image,
        OcrOptions options,
        CancellationToken cancellationToken);
}
```

A implementação inicial será:

```text
RapidOcrEngine
```

Essa abstração existe por um motivo concreto:

**permitir substituir o mecanismo de OCR no futuro sem modificar o fluxo de captura e ações.**

Não criar abstrações adicionais para cada etapa interna do OCR.

---

# 13. OcrResult

O OCR não deve retornar somente uma string.

O resultado deve possuir estrutura suficiente para futuras funcionalidades.

Conceitualmente:

```csharp
public sealed class OcrResult
{
    public string Text { get; init; }

    public IReadOnlyList<OcrBlock> Blocks { get; init; }

    public TimeSpan ProcessingTime { get; init; }
}
```

Um bloco pode conter informações como:

```csharp
public sealed class OcrBlock
{
    public string Text { get; init; }

    public float Confidence { get; init; }

    public Rectangle Bounds { get; init; }
}
```

Os detalhes exatos podem ser adaptados à API do RapidOcrNet.

Não adicionar propriedades que não sejam úteis para o V0.1.

---

# 14. OCR engine

A implementação `RapidOcrEngine` deve:

- carregar o modelo necessário;
- executar OCR localmente;
- aceitar uma imagem;
- retornar `OcrResult`;
- respeitar `CancellationToken` quando tecnicamente possível;
- não possuir lógica de UI;
- não acessar clipboard;
- não abrir janelas;
- não salvar arquivos.

O OCR deve ser independente da interface gráfica.

---

# 15. Inicialização do OCR

Decisão implementada: **lazy loading via `OcrCoordinator`**.

```text
Application Start
      │
      ▼
Application Ready (nenhum modelo carregado)
      │
      ▼
First Recognition
      │
      ▼
OcrCoordinator creates the engine (thread-pool thread)
      │
      ▼
Recognize (engine reused for all later runs)
```

- o engine (`RapidOcrEngine`) é criado uma única vez, na primeira requisição de reconhecimento, em uma thread da pool (nunca na UI thread — o carregamento dos modelos leva centenas de ms);
- inicialização falha deixa o coordenador utilizável: a próxima requisição tenta criar novamente;
- reconhecimentos são serializados (`SemaphoreSlim`), pois a biblioteca não documenta inferência concorrente em uma instância;
- o `App` descarta o coordenador (e o engine, se criado) no encerramento.

Não criar um complexo sistema de gerenciamento de modelos.

---

# 16. OCR e UI

O OCR nunca deve bloquear a UI thread.

Operações potencialmente demoradas devem ser executadas de maneira assíncrona.

Durante o processamento, a interface deve apresentar um estado de loading.

Exemplo:

```text
Capturing...
Preparing image...
Recognizing text...
```

As mensagens podem ser simplificadas caso uma etapa seja muito rápida para justificar apresentação individual.

---

# 17. Actions

As ações representam o que o usuário pode fazer com o resultado da captura.

V0.1:

```text
Generate Text   (implementado: resultado na janela principal + cópia de texto)
Copy Image      (implementado: M11)
Save Image      (implementado: M12)
```

Modo Direto (V0.3): as três ações também podem executar imediatamente
após a seleção, sem interação com a janela de resultado, através dos
hotkeys diretos configuráveis (§22). O `DirectActionRunner` (`UI/`) reusa
os serviços existentes da aplicação — `CropImageCopier`, `OcrTextCopier`,
`CropImageSaver` e o núcleo de reconhecimento compartilhado — e reporta o
resultado por notificação discreta na bandeja (sem janela). Na ação
"salvar imagem", a política de salvamento das configurações (diálogo
manual ou pasta automática) é consultada no momento da ação, então uma
troca de configuração vale para a próxima ação sem reinício.

Cada ação deve receber somente os dados necessários para executá-la.

Não criar um framework genérico de plugins de ações no V0.1.

Uma abstração simples pode ser introduzida quando houver mais de uma implementação realmente beneficiada por ela.

---

# 18. Generate Text

O fluxo (implementado): o resultado é apresentado no painel de resultado da janela principal (a janela principal é a view do `OcrRunState` do `App`), e `OcrTextCopier` copia o texto sob demanda.

O painel deve:

- exibir o texto extraído;
- permitir seleção (somente leitura — o texto não é editado);
- permitir copiar o texto (ação explícita);
- nunca copiar automaticamente.

O CapParse não deve substituir automaticamente o clipboard do usuário apenas por executar OCR.

---

# 19. Copy Image

Implementação (M11): `CropImageCopier` converte o bitmap do crop em um `BitmapSource` Bgra32 congelado (pixels copiados verbatim; 32bpp ARGB mapeia 1:1) marcado com o DPI efetivo do monitor da seleção (`MonitorDiscovery.GetEffectiveDpiForSelection`, fallback 96), e `WpfImageClipboard` o coloca no clipboard do Windows como DIB em memória (a chamada deve ocorrer na UI thread/STA).

Regras mantidas:

- não salvar a imagem temporariamente em disco apenas para copiá-la;
- o clipboard recebe sua própria cópia dos pixels; o crop continua pertencendo ao `App` (nunca é descartado pelo copier);
- falhas de clipboard são relatadas como resultado com mensagem amigável, nunca lançadas;
- feedback visual de sucesso na janela principal.

---

# 20. Save Image

Implementação (M12): `CropImageSaver` converte o bitmap do crop em `BitmapSource` Bgra32 congelada reaproveitando `CropImageCopier.ToBitmapSource` (mesmos pixels e tag de DPI da cópia de imagem), e a grava como PNG (`PngBitmapEncoder`, sem arquivo temporário). `WpfCropImageSaveDialog` (seam `ICropImageSaveDialog`) mostra o diálogo padrão de salvar do Windows (`Microsoft.Win32.SaveFileDialog`), com nome sugerido único (`CapParse-<data>-<hora>.png`), a pasta Imagens do usuário como diretório padrão (quando existe) e filtro apenas PNG; o nome escolhido é normalizado para extensão `.png` (o conteúdo é sempre PNG).

Regras mantidas:

- salvamento sempre explícito: a aplicação nunca salva automaticamente;
- cancelamento do diálogo é um resultado normal (nenhum arquivo é gravado e nenhuma mensagem é exibida);
- o crop continua pertencendo ao `App` (nunca é descartado pelo saver);
- falhas de gravação (caminho inválido, acesso negado, arquivo em uso) são relatadas como resultado com mensagem amigável, nunca lançadas;
- feedback visual de sucesso na janela principal ("Imagem salva!");
- Modo Direto, política automática (V0.3): `CropImageSaver.TrySaveToFolder` grava na pasta configurada, sem diálogo, com o nome gerado pela mesma convenção tornado único (sufixos ` (2)`, ` (3)`…), de modo que nenhum arquivo existente é sobrescrito; pasta ausente/inválida falha com mensagem amigável.

---

# 21. Clipboard

O acesso ao clipboard fica isolado em pequenas seams testáveis, já implementadas:

```text
UI/
├── IRawTextClipboardWriter (Win32TextClipboard)
├── IImageClipboard         (WpfImageClipboard)
├── OcrTextCopier           (copia o texto reconhecido; nunca copia vazio)
└── CropImageCopier         (copia a imagem do crop, com DPI)
```

Essa camada lida com:

- texto;
- imagem.

As seams permitem que os testes substituam o clipboard real por fakes.

Canal de **texto** (único nos dois modos, V0.3): a escrita vai pela API Win32 crua — `OpenClipboard` com a janela da thread de chamada + `EmptyClipboard` + `SetClipboardData(CF_UNICODETEXT)`, exatamente os dados que o caminho WPF colocaria no clipboard. O caminho OLE do WPF foi removido como writer de texto (`ITextClipboard`/`WpfTextClipboard` excluídos, código morto): seu loop interno de 10 × 100 ms na thread de chamada, somado a qualquer política externa de retentativa, transformava um clipboard que não podia ser aberto em um stall de ~3,6 s da UI — e no defeito do trace-75 ambos os canais (OLE e Win32) falharam no nível Win32, então alternar entre eles não resolvia (ver `docs/development.md` §74–§76). O writer possui a política de open limitada: retenta apenas falhas transitórias **lentas** (o sistema esperou um dono vivo de lock); falha **rápida** = dono não-responsivo, e nenhuma retentativa limpa esse lock, então para na hora.

Canal de **imagem** (inalterado): o caminho WPF (DIB em memória, com DPI).

Não criar um sistema genérico de integração com todos os formatos possíveis.

---

# 22. Global Hotkey

Os hotkeys globais devem funcionar mesmo quando o CapParse não estiver em primeiro plano.

O hotkey padrão do Modo Tradicional é:

```text
Ctrl + Shift + X
```

O sistema deve permitir alterar o atalho nas configurações (implementado no M13; a janela `SettingsWindow` é transacional — ver §29).

A implementação utiliza Win32 interop (`Platform/GlobalHotkey`, uma janela oculta que recebe os `WM_HOTKEY`).

Implementação (V0.3, Modo Direto): o sistema registra **múltiplos** hotkeys globais, um por id de slot (`Configuration/HotkeySlots`):

```text
1  Capture          — captura tradicional (Ctrl + Shift + X por padrão)
2  DirectCopyImage  — direto: copiar imagem
3  DirectCopyText   — direto: OCR + copiar texto
4  DirectSaveImage  — direto: salvar imagem
```

Regras:

- **Modos mutuamente exclusivos**: no Modo Tradicional só o hotkey de captura é registrado; no Modo Direto só os slots diretos configurados (um slot não configurado não registra nada, e um lançamento já configurado para o Modo Direto nunca registra o hotkey tradicional).
- A combinação tradicional é uma **preferência**: desregistrá-la (Modo Direto) nunca a remove das configurações — ela fica livre para ser atribuída a um slot direto, e voltar ao Modo Tradicional a registra novamente.
- O hotkey tradicional e o item "Capturar" da bandeja compartilham o único ponto de entrada da captura tradicional, guardado pela função pura `HotkeyTransaction.TraditionalCaptureAllowed` (modo comitado × modo pendente da janela de configurações aberta): enquanto o Modo Direto está em vigor (comitado ou pendente), nenhuma origem de gatilho — `WM_HOTKEY` antigo enfileirado, registro que não deveria existir, clique no menu — inicia uma captura tradicional. A desregistração suspende a combinação imediatamente enquanto a janela de configurações segura um modo direto pendente (duração do mapeamento), e a restaura ao fechar (`CaptureHotkeyCoordinator`).
- Uma falha de `RegisterHotKey` (combinação em uso por outro aplicativo — ou por outro id do próprio processo) nunca deixa o id em estado meio-aplicado: o id mantém a combinação anterior (ou fica desregistrado). A combinação configurada é preservada nas configurações e a falha é reportada com mensagem amigável.
- O hotkey tradicional usa a cadeia de recuperação (solicitada → anterior ativo → padrão — `HotkeyRecovery`); as decisões de registro/desregistro de cada transação são funções puras em `Configuration/HotkeyTransaction` e `Configuration/DirectHotkeyApplier`, testáveis sem Windows.
- No startup, `Configuration/StartupHotkeys` registra a família do modo comitado **sem nenhuma UI** e devolve no máximo um aviso; o `App` o mostra depois (ver §25, ciclo de vida).
- O que os atalhos são agora é descrito por um único modelo, `Configuration/ShortcutStatus` (configurações comitadas + modo pendente da janela de configurações + registros vivos), calculado sob demanda por `App.Shortcuts`. A dica da `MainWindow`, o texto da primeira execução, a nota das Configurações, o item "Capturar" e o tooltip leem esse modelo; `App.ShortcutsChanged` avisa as views quando uma das entradas muda.

A lógica de hotkey não deve conhecer a lógica de captura.

Ela apenas deve disparar o ponto de entrada da captura correspondente ao slot (tradicional guardado, ou a ação direta do slot).

---

# 23. Tray

O CapParse permanece disponível na área de notificação do Windows.

Menu (pt-BR):

```text
Abrir CapParse
Capturar
Iniciar com o Windows   (marcado conforme o estado real no Windows)
Configurações
Sair
```

"Abrir CapParse" chama `RestoreMainWindow`; "Iniciar com o Windows" chama o mesmo caminho da primeira execução (`StartWithWindows.Choose`), ver §29.1.

Comportamento (implementado):

### Double Left Click

Restaura a janela principal (`RestoreMainWindow()`): mostra uma janela oculta, restaura uma minimizada e ativa a janela. Nunca inicia captura.

### Right Click

Exibe o menu.

### Capturar

Inicia a captura tradicional através do **mesmo ponto de entrada guardado** do hotkey global (§22): no Modo Tradicional o item está habilitado e funciona como antes; enquanto o Modo Direto está em vigor (comitado, ou pendente na janela de configurações aberta) o item fica visualmente **desabilitado** e seu ponto de entrada recusa a captura — o estado visual e a ação nunca divergem. O estado do item é sincronizado em todos os pontos em que o modo muda (startup, salvamento das configurações, toggle pendente na janela aberta e fechamento dela), sem reinício.

### Configurações

Abre a janela de configurações (`SettingsWindow`; implementado no M13). A mesma entrada (`ShowSettings`) é exposta como botão de engrenagem na linha de título da `MainWindow`; as duas rotas compartilham o comportamento de uma única instância — uma janela já aberta é ativada, nunca duplicada.

### Sair

Encerra a aplicação e libera recursos.

### Tooltip

O tooltip do ícone é o companheiro passivo e sempre disponível das confirmações transitórias (o toast some, o tooltip fica). Prioridade fixa (implementado, V0.3): (1) no Modo Direto sem nenhum atalho configurado, o lembrete de configurar os atalhos (nunca enterrado por um resultado antigo); (2) com um resultado confirmado, a linha do último resultado ("CapParse — última: {mensagem}") — a confirmação mais recente sempre substitui a linha anterior, então uma falha nunca deixa um sucesso antigo de pé; (3) sem resultado, o nome do aplicativo ("CapParse"). A combinação mais longa real fica abaixo do limite de 127 caracteres do shell. O estado reflete apenas as configurações comitadas e o último resultado registrado: um modo pendente na janela de configurações aberta nunca muda o tooltip.

O hotkey e o menu do tray devem compartilhar exatamente o mesmo fluxo de captura.

Não implementar dois sistemas diferentes para iniciar captura.

---

# 24. StartCapture

`StartCapture()` representa a entrada principal do fluxo de captura.

Conceitualmente:

```text
StartCapture()
    │
    ├── Validate state
    ├── Capture monitors
    ├── Create overlays
    ├── Wait for selection
    ├── Crop image
    ├── Close overlays
    └── Start processing
```

Essa operação deve coordenar o processo.

Ela não deve conter toda a implementação detalhada de cada etapa.

---

# 25. Estado da aplicação

O V0.1 impede estados inválidos simples. Implementação atual:

- **Captura:** a flag `_captureInFlight` no `App` bloqueia novos gatilhos enquanto uma tentativa está em andamento (incluindo a construção da sessão, que é assíncrona: `FrozenOverlaySession.CreateAsync` cede a UI thread entre as etapas em passes assíncronos do Dispatcher — `PumpDispatcherAsync`/`WaitForFirstRenderAsync`, sem nenhum bombeamento síncrono; um shutdown do Dispatcher aborta a construção, que fecha as janelas já criadas e executa o callback de fechamento). Falhas nunca deixam a aplicação bloqueada.
- **OCR:** `OcrRunState` é o estado explícito das execuções — `Idle`, `Processing`, `Succeeded`, `NoText`, `Failed` — com ids de execução: apenas a execução mais recente pode completar, falhar ou cancelar o estado, então um reconhecimento obsoleto jamais sobrescreve um mais novo nem deixa a interface presa em `Processing`. O OCR das ações diretas (V0.3) percorre o mesmo núcleo: uma execução direta atualiza estado e histórico exatamente como qualquer captura, e uma execução superseded/cancelada permanece silenciosa em ambos os modos.
- **Ações diretas (V0.3):** a guarda `_captureInFlight` é compartilhada pelo fluxo tradicional e pelas ações diretas — nenhuma segunda captura (de qualquer espécie) inicia enquanto uma está em andamento; o feedback das ações diretas usa o toast próprio do aplicativo (§73 de `development.md`; nunca uma janela modal), e uma notificação que não pode ser exibida (ex.: encerramento) é descartada, nunca falha.
- **Histórico:** `OcrHistory` guarda, em memória e por sessão, os resultados reconhecidos (mais recente primeiro, com limite de entradas); apenas execuções que completam validamente gravam entrada.
- **Ciclo de vida:** `AppLifecycle` (`Starting → Running → ShuttingDown`). `ShuttingDown` é final e marcado no **pedido** de encerramento (item "Sair", falha do mutex, ou `OnExit` quando o encerramento veio de outro caminho), porque `Dispatcher.HasShutdownStarted` só fica verdadeiro depois de `OnExit`. A partir daí nenhuma etapa registra atalhos, inicia captura, abre janela ou mostra mensagem. O fim do startup é `StartupSequence`: registrar (sem UI) → publicar os atalhos → no máximo um aviso modal → parar se o encerramento foi pedido durante o aviso → primeira execução → `Running`. Ordem completa: leitura das settings (construtor) → `LaunchPlan` → mutex (ou a decisão da segunda execução, §29.2) → canal de restauração → reconciliação da entrada de inicialização do Windows (§29.1) → `OnExplicitShutdown` → tema → runner → `MainWindow` (mostrada só em lançamento manual) → bandeja → `StartupSequence`.

Não criar uma máquina de estados complexa.

Um enum e controles equivalentes são suficientes.

---

# 26. Errors

Erros devem ser tratados em nível de usuário.

O usuário não deve receber:

```text
System.NullReferenceException
Win32Exception 0x...
```

como única mensagem.

Exemplo:

```text
Could not capture the screen.

Try again.
```

ou:

```text
OCR failed.

Try again or close.
```

Detalhes técnicos podem ser registrados para diagnóstico.

O V0.1 não precisa de um sistema complexo de logging.

---

# 27. UI Thread

A UI deve permanecer responsiva.

Não executar diretamente na UI thread:

- OCR;
- operações pesadas de imagem;
- inicialização pesada;
- processamento prolongado.

A criação e manipulação de controles WPF deve permanecer na UI thread quando necessário.

Não usar `Task.Run()` indiscriminadamente.

Cada operação assíncrona deve ter uma razão concreta.

---

# 28. Cancellation

Operações canceláveis devem aceitar `CancellationToken` quando isso fizer sentido.

O principal caso do V0.1 é permitir que operações futuras de processamento sejam canceladas de forma limpa.

Não criar um sistema global de cancelamento.

O cancelamento da seleção pelo usuário através de `ESC` deve ser tratado diretamente pelo fluxo de captura.

---

# 29. Configuration

As configurações do V0.1 devem ser mínimas.

Inicialmente:

```text
Capture Hotkey
```

A configuração deve:

- carregar ao iniciar;
- utilizar valores padrão quando não existir configuração;
- salvar alterações;
- validar o hotkey.

Não criar dezenas de opções de configuração.

**Implementação (M13, estendida no M14 e no V0.3 — Modo Direto):** a pasta `Configuration/` do projeto principal contém:

- `HotkeySetting` — o valor persistido (flags de modificador do Win32 + código de tecla virtual), com validação (pelo menos um de Ctrl/Alt/Windows + letra, dígito ou F1–F24; os códigos de tecla virtual das F-keys, 0x70–0x87, não colidem com nenhuma outra tecla) e exibição (`"Ctrl + Shift + X"`);
- `HotkeyRecovery` — a cadeia de recuperação pura (solicitada → anterior ativo → padrão → nenhum atalho), usada pelo startup e pela janela de Settings; a aplicação fornece a função que executa os `RegisterHotKey`;
- `HotkeySlots` — os ids estáveis de hotkey, um por slot (captura = 1; os três slots diretos = 2–4, §22);
- `HotkeyConflictValidator` — validação pura de conflitos entre os slots que estarão ativos no modo de destino (no Tradicional: só a captura; no Direto: os slots diretos entre si — as famílias nunca conflitam, sendo os modos mutuamente exclusivos);
- `HotkeyTransaction` — as decisões puras conscientes do modo (registro no startup, transições entre modos, o guard `TraditionalCaptureAllowed`);
- `CaptureHotkeyCoordinator` — o dono operacional do registro do hotkey de captura tradicional (startup por modo, suspensão pelo modo pendente da janela, plano de salvamento e rollback);
- `DirectHotkeyApplier` — a aplicação/liberação/rollback pura dos registros dos slots diretos;
- `HotkeyRecording` — suspende os atalhos do próprio aplicativo enquanto uma combinação é gravada e os devolve quando as teclas são soltas;
- `SettingsValidation` — o que torna as configurações pendentes inaceitáveis, decidido só ao salvar (a gravação de uma combinação não depende das outras);
- `DirectModeStatus` — o modelo de estado pequeno do Modo Direto na janela de configurações (mensagem de status e aviso por slot — funções puras);
- `ShortcutStatus` — os atalhos em vigor e os textos que os descrevem (§22); `StartupHotkeys` — o registro do startup, sem UI;
- `FirstRunMode` — aplica o modo escolhido na primeira execução pela transação das configurações (o Tradicional desliga um Modo Direto que o arquivo já tenha);
- `ImageSavePolicy` — a política de salvamento da ação direta "salvar imagem" (manual = diálogo a cada ação; automático = pasta configurada);
- `AppSettings` — só os valores. **Cada campo tem fallback próprio**: um arquivo legado lê o Modo Direto desativado, slots não configurados, política manual e pasta vazia, de modo que uma atualização nunca ativa o Modo Direto; um valor não reconhecido degrada apenas a si mesmo;
- `SettingsDocument` — o formato: bytes ↔ configurações, sem disco. Um único registro de campos (`Fields`) rege leitura, escrita, cópia, comparação e fusão. Escrever **edita o documento anterior**: propriedades desconhecidas e valores não alterados são mantidos. Texto malformado, nomes repetidos (em qualquer nível) e escapes inválidos tornam o documento inválido, em vez de serem lidos com perda;
- `SettingsStore` — o único código que lê ou grava `%LOCALAPPDATA%\CapParse\settings.json`. Cada gravação parte de um `SettingsSnapshot` e só substitui o arquivo se ele ainda tiver exatamente aquele conteúdo. Duas fases: `Prepare` (trava, verificações, backup, arquivo novo) e `Commit` (nova comparação e rename);
- `SettingsFileSystem` — as operações de arquivo, substituíveis nos testes para simular falhas e interrupções;
- `SettingsSession` / `SettingsEdit` — as configurações em vigor, a edição pendente (fusão de três vias) e o que o usuário precisa saber. Não conhece janelas nem hotkeys: quem aplica informa como ativar;
- `SettingsNotice` — os textos dos avisos, não modais.

**Gravação** (o resultado é sempre explícito; nada é substituído em silêncio):

| Arquivo em disco | Automática (primeira execução) | Explícita (Configurações) |
|---|---|---|
| Inexistente | Grava, se já não existia na leitura | Grava |
| Igual ao lido, íntegro | Grava | Grava |
| Igual ao lido, com valores não reconhecidos | Grava mantendo-os; recusa se precisaria trocá-los | Backup e substitui os valores não reconhecidos |
| Inválido ou de outra versão | Recusa | Backup e substitui |
| Válido e diferente do lido | Recusa | Recusa, recarrega sob a edição e pede revisão |
| Inacessível | Recusa | Recusa |

**Garantias**: o arquivo contém sempre o conteúdo anterior ou o novo completo, enquanto o rename do sistema de arquivos for atômico (NTFS na mesma pasta); o arquivo novo e o backup são forçados ao disco e relidos antes de receberem o nome definitivo; tudo que se chama `settings.json.<data-hora>[-n].bak` está completo quando recebe esse nome e nunca é sobrescrito pelo aplicativo; instâncias do CapParse se excluem por `settings.json.lock` (liberado pelo Windows se o processo morrer; o arquivo vazio permanece).

**Recuperação**: uma gravação interrompida deixa no máximo `settings.json.<32 hex>.tmp`, que nunca é a única cópia de nada e é apagado na gravação seguinte, sob a trava. A leitura nunca apaga nem restaura.

**Limites**: entre a última comparação e o rename, um programa que não usa a trava (editor, versões até a beta.4) pode gravar e ter a sua escrita substituída; o rename em si não é forçado ao disco, então uma queda de energia logo após "salvo" pode voltar ao conteúdo anterior; o hardware pode ignorar o flush; um link simbólico é substituído pelo arquivo; ACLs específicas do arquivo não são copiadas.

Os campos do arquivo:

```text
CaptureHotkey          — a combinação tradicional (preferência preservada entre os modos)
FirstRunPresented      — a apresentação de primeira execução só aparece uma vez
ThemePreference        — Sistema / Claro / Escuro
DirectModeEnabled      — o Modo Direto (padrão false: uma atualização não o ativa sozinha)
DirectCopyImageHotkey  — slot direto: copiar imagem (null = não configurado)
DirectCopyTextHotkey   — slot direto: OCR + copiar texto (null = não configurado)
DirectSaveImageHotkey  — slot direto: salvar imagem (null = não configurado)
DirectSavePolicy       — Manual (diálogo) / Automático (pasta)
DirectSaveFolder       — a pasta da política automática (validada antes da aplicação)
StartWithWindowsEnabled — a preferência de iniciar com o Windows (padrão false; a entrada real é do WindowsStartupManager)
```

O arquivo contém somente combinações de teclas, flags e preferências — nenhum dado pessoal nem conteúdo capturado.

A janela de configurações é **transacional** (V0.3): os controles editam apenas uma cópia pendente (clone); **Salvar** valida (conflitos de hotkey entre os slots ativos no modo de destino; a política automática exige uma pasta existente), aplica (hotkey de captura pela cadeia de recuperação, slots diretos, entrada de inicialização do Windows, tema) e só então persiste; **Cancelar**/fechar descarta a pendência. Qualquer falha restaura o estado operacional anterior e não persiste nada (ver §22).

## 29.1 Inicialização com o Windows

- **Três estados distintos:** a preferência do usuário (`AppSettings.StartWithWindowsEnabled`, dono `SettingsSession`/`SettingsStore`); o que o Windows tem (`WindowsStartupManager.GetState()`: `NotRegistered`, `Registered`, `Stale`, `Unreadable`, `Unavailable`); e o resultado de cada sincronização (`StartupSyncResult`). A preferência nunca é tomada como prova de que a entrada existe; as views mostram o estado real.
- **Mecanismo:** `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, valor `CapParse` (`Platform/RunKeyStartupRegistry`), sem privilégios de administrador. Comando: `"<Environment.ProcessPath>" --autostart`, entre aspas (caminhos com espaços), sem depender do diretório de trabalho. Executável inválido (desconhecido, relativo, não `.exe`, `dotnet.exe`, inexistente, com aspas) nunca é registrado. Só o valor `CapParse` é lido, escrito ou removido; a operação é idempotente (sem escrita quando já está certa); uma entrada obsoleta é substituída no mesmo valor (nunca duplicada); toda escrita é relida e, se não confere, desfeita.
- **Transação:** a entrada muda no `ActivateSettings`, **depois** de a gravação ter sido preparada (`SettingsSession.Apply`: arquivo que não pode ser substituído recusa antes de qualquer efeito) e **depois** dos atalhos. Preferência alterada que o Windows não aceita rejeita a alteração inteira (atalhos restaurados, arquivo intocado). Preferência inalterada nunca bloqueia um salvamento: só uma tentativa silenciosa de reparar a entrada. Falha só na escrita do arquivo: vale para a sessão (regra existente) e o próximo início devolve a entrada ao que o arquivo diz.
- **Reconciliação no início:** só com o arquivo lido por inteiro (`Loaded`), a entrada segue a preferência: executável movido/atualizado é registrado de novo; entrada não desejada é removida. Com padrões (arquivo ausente, inválido, inacessível ou parcialmente compreendido) nada é alterado.
- **Escolhas diretas** (bandeja, primeira execução): `StartWithWindows.Choose` — pela transação quando a preferência muda (gravação automática), só a entrada quando a preferência já diz o mesmo; o resultado traz o estado real.
- **Lançamento pelo Windows:** `LaunchPlan` reconhece `--autostart`: sem `MainWindow.Show()`, sem primeira execução (não é marcada como mostrada), sem modal (o aviso de atalho espera a janela principal; uma segunda instância sai em silêncio). Bandeja, atalhos e configurações iniciam como num lançamento manual.
- **Debug isolado:** `StartupRegistryFactory` — Release usa o `Run` real; Debug com perfil isolado usa `IsolatedStartupRegistry` (arquivo `startup-registry.txt` no perfil); Debug sem perfil isolado não tem lista (`Unavailable`), então uma cópia de desenvolvimento nunca é registrada no Windows. Testes usam um `Run` falso em memória; nenhum teste abre o Registro.

## 29.2 Instância única e restauração

- **Exclusão:** o mutex `CapParse.SingleInstance.v1` (sem `Global\`, por sessão; `SingleInstanceGuard`) continua sendo o único árbitro de qual processo é a instância. É adquirido na thread da UI, no início do `OnStartup`, antes de qualquer janela, bandeja ou atalho; em Debug isolado o nome ganha o sufixo do perfil.
- **Canal de restauração** (beta.6, M-UX7): um evento nomeado auto-reset ao lado do mutex (`<nome do mutex>.Restore`, `Platform/InstanceRestoreChannel`). A instância o cria logo após adquirir o mutex e espera nele pelo pool de threads (`RegisterWaitForSingleObject`, sem thread dedicada). O protocolo é o próprio sinal — um evento não carrega dados, então nada além de "apresentar a janela" pode ser pedido —, e o namespace da sessão (sem `Global\`, como o mutex) o restringe à sessão do usuário. Sinais que chegam antes de um ser tratado se fundem em um (apresentar a janela é idempotente).
- **Segunda execução manual:** não obteve o mutex → `InstanceHandoff.Resolve`, até 20 tentativas com 100 ms entre elas (≈ 2 s no máximo, nunca indefinido): cada tentativa tenta de novo o mutex (a instância pode estar saindo — então este lançamento vira a instância e inicia normalmente) e depois sinaliza o canal (a instância pode estar iniciando, ainda sem o ouvinte). Sinalizou → sai sem mensagem; sem resposta no limite → "Já existe uma instância do CapParse em execução." e sai. Tudo isso antes de qualquer janela, bandeja, atalho ou gravação: um lançamento que sai não criou nenhum deles e não registrou atalho.
- **Foreground antes do sinal** (beta.7, M-REL3): o Windows só deixa definir a janela em primeiro plano sob as regras do `SetForegroundWindow`. A segunda execução, iniciada pelo usuário, costuma cumpri-las; a instância, em segundo plano, não, e o `Activate()` de uma janela já visível só piscaria na barra de tarefas. Por isso, imediatamente antes de cada sinal, `InstanceHandoff.Resolve` chama `beforeSignal` (não há concessão na tentativa em que o mutex é obtido; tentativas anteriores, que sinalizaram sem resposta, já podem ter concedido), e o `App` passa ali `ForegroundHandoff.GrantToRunningInstance`: `AllowSetForegroundWindow(pid)` para o único processo com o mesmo nome de executável, na mesma sessão, diferente do próprio. Zero ou mais de um candidato → nada é concedido (perfis isolados do Debug podem coexistir). A concessão nunca altera a decisão nem impede o sinal: falhas esperadas viram "no unique instance", e exceções inesperadas são entregues ao `CAPPARSE_TRACE` (só o tipo) e tratadas como sem concessão. Sem concessão, vale o comportamento anterior. A concessão não garante a ativação: o Windows ainda pode negá-la (limites em `development.md` §86.7). Não se usa `ASFW_ANY`, `AttachThreadInput`, `SetForegroundWindow` direto nem simulação de teclas; o protocolo do canal não muda.
- **Segunda execução pelo Windows** (`--autostart`): sai em silêncio, sem esperar e sem pedir a janela.
- **Na instância:** o pedido chega numa thread do pool e é entregue à thread da UI (`Dispatcher.BeginInvoke`), onde passa pelo mesmo `RestoreMainWindow` da bandeja (desfaz a minimização, mostra a janela oculta, ativa; decisão pura em `UI/WindowRestore`). Depois do pedido de encerramento o pedido é descartado.
- **Encerramento:** o ouvinte é liberado primeiro — no "Sair" (`ExitApplication`, logo após `BeginShutdown`) e no `OnExit`, antes do mutex —; `Dispose` impede novos callbacks e espera, com limite, o que estiver em andamento. Uma execução posterior não encontra ouvinte: obtém o mutex quando o processo acaba, ou informa que ainda há uma instância.
- **Limite:** o canal não confirma que a janela apareceu; a segunda execução só sabe que o ouvinte da instância existia e foi sinalizado.

---

# 30. DPI

O aplicativo deve utilizar comportamento compatível com:

```text
PerMonitorV2
```

A captura deve trabalhar corretamente com DPI diferente entre monitores.

Não assumir:

```text
96 DPI
100%
```

como condição universal.

O sistema deve distinguir corretamente:

- coordenadas lógicas WPF;
- coordenadas físicas de pixels;
- coordenadas do desktop virtual.

Essa conversão é uma parte crítica da implementação de captura.

---

# 31. Win32 interop

Win32 interop é permitido quando necessário para:

- captura;
- hotkeys;
- DPI;
- informações de monitores;
- clipboard;
- integração com tray;
- outras operações específicas do Windows.

Interop deve ser isolado sempre que possível.

Não espalhar chamadas Win32 diretamente por toda a aplicação.

---

# 32. Testes

O projeto de testes deve validar principalmente lógica que possa ser testada sem uma sessão gráfica real.

Exemplos:

- validação de seleção;
- conversão de coordenadas;
- configuração de hotkey;
- transformação de resultados OCR;
- comportamento de ações que possa ser isolado;
- regras de estado.

Testes de integração com:

- múltiplos monitores;
- DPI real;
- clipboard real;
- WPF;
- Win32;

podem ser adicionados posteriormente.

Não criar uma infraestrutura complexa de testes de UI no V0.1.

---

# 33. Dependências

Cada dependência deve possuir uma justificativa concreta.

V0.1 deve evitar:

- frameworks de DI;
- MediatR;
- AutoMapper;
- Prism;
- ReactiveUI;
- bibliotecas de MVVM desnecessárias;
- containers de serviços;
- sistemas de plugin;
- bancos de dados;
- frameworks de logging pesados;
- bibliotecas de captura adicionais sem necessidade.

Se o .NET ou o WPF resolver o problema adequadamente, utilizar a solução nativa.

---

# 34. MVVM

O projeto pode utilizar uma separação simples entre:

- lógica;
- estado;
- apresentação.

Não é necessário introduzir um framework MVVM.

Se um ViewModel simples melhorar claramente a testabilidade ou organização de uma tela, ele pode ser criado.

Não criar ViewModels para cada pequena janela ou controle apenas por seguir uma convenção arquitetural.

---

# 35. Dependency Injection

Não utilizar um container de Dependency Injection no V0.1.

As dependências podem ser construídas explicitamente.

Exemplo:

```csharp
var ocrEngine = new RapidOcrEngine(...);
var captureService = new CaptureService(...);
```

Interfaces devem existir somente quando houver uma razão concreta, principalmente:

- substituição de implementação;
- testes;
- isolamento de plataforma.

---

# 36. Logging

O V0.1 deve possuir diagnóstico suficiente para descobrir falhas sem poluir a experiência do usuário.

Utilizar uma solução simples.

Não criar:

- sistema distribuído de logs;
- telemetria;
- analytics;
- envio automático de erros;
- serviços externos.

CapParse é local-first.

---

# 37. Privacidade

A imagem capturada deve permanecer local.

O V0.1:

- não envia screenshots para servidores;
- não envia OCR para servidores;
- não exige conta;
- não exige API key;
- não depende de conexão com a internet para OCR.

A ausência de rede deve ser uma condição normal de funcionamento.

---

# 38. Memória

O sistema trabalha com screenshots potencialmente grandes.

Evitar duplicações desnecessárias das imagens em memória.

Sempre que possível:

```text
Screen Capture
      │
      ▼
Image
      │
      ├── Overlay
      │
      └── Selected Crop
```

Após o término da captura, recursos que não são mais necessários devem ser liberados.

Não implementar cache complexo no V0.1.

---

# 39. Arquitetura conceitual

A arquitetura pode ser entendida como:

```text
┌──────────────────────────────────────────────┐
│                     UI                       │
│ Tray / Overlay / Result / Settings          │
└──────────────────────┬───────────────────────┘
                       │
                       ▼
┌──────────────────────────────────────────────┐
│                  Workflow                    │
│ CaptureCoordinator / Application State       │
└───────────────┬───────────────────┬──────────┘
                │                   │
                ▼                   ▼
┌──────────────────────┐   ┌──────────────────┐
│       Capture        │   │       OCR        │
│ Monitor / Selection  │   │ IOcrEngine       │
└──────────────────────┘   └──────────────────┘
                │                   │
                └─────────┬─────────┘
                          ▼
                 ┌──────────────────┐
                 │     Actions      │
                 │ Copy / Save /    │
                 │ Generate Text    │
                 └──────────────────┘

                 Platform
             ┌───────────────────┐
             │ Win32 / Clipboard │
             │ Hotkey / DPI      │
             │ Monitor           │
             └───────────────────┘
```

A arquitetura não deve crescer além disso sem necessidade.

---

# 40. O que NÃO implementar no V0.1

Explicitamente fora da arquitetura atual:

- IA generativa;
- visão multimodal;
- OpenAI;
- Ollama;
- servidores locais;
- API keys;
- tradução;
- tabelas;
- Excel;
- CSV;
- JSON;
- Markdown;
- PDF;
- código;
- fórmulas;
- QR code;
- barcode;
- gravação de vídeo;
- edição de imagem;
- anotações;
- histórico;
- sincronização;
- banco de dados;
- login;
- cloud;
- plugins;
- sistema de extensões;
- Linux;
- macOS;
- Android;
- iOS.

Esses recursos podem existir posteriormente.

A arquitetura deve evitar bloqueá-los, mas não deve implementá-los antecipadamente.

---

# 41. Regra de evolução

Antes de adicionar uma nova abstração, perguntar:

1. Existe mais de uma implementação?
2. Existe uma necessidade real de teste?
3. Existe uma fronteira de plataforma?
4. A abstração reduz complexidade ou apenas a move?
5. Ela é necessária para o milestone atual?

Se a resposta for não, não criar a abstração.

---

# 42. Regra para o agente de desenvolvimento

O agente de desenvolvimento deve:

- seguir este documento;
- seguir `product.md`;
- seguir `ui.md`;
- não inventar requisitos;
- não adicionar funcionalidades fora do milestone;
- não adicionar dependências sem justificativa;
- não criar abstrações prematuras;
- explicar mudanças arquiteturais relevantes antes de implementá-las;
- manter o projeto compilável;
- adicionar testes quando houver lógica testável;
- executar os testes antes de concluir um milestone;
- não modificar documentos de produto para justificar uma implementação que fugiu do escopo.

Quando existir conflito entre uma implementação desejada e este documento, parar e solicitar decisão antes de expandir o escopo.

---

# 43. Critério arquitetural principal

A arquitetura do CapParse V0.1 deve ser julgada por uma pergunta simples:

> "Isso torna o próximo passo mais fácil sem tornar o código atual desnecessariamente complexo?"

Se não, não deve ser adicionado.

O objetivo do V0.1 é estabelecer uma fundação pequena, funcional e confiável.

Não construir o CapParse inteiro antecipadamente.

---

# 44. Estado da implementação (verificado)

Seção de continuidade: o que realmente existe no código versus o que este documento apenas descreve como alvo. Atualizada na consolidação documental pós-M11 (2026-10) e revista na Missão 08 (2026-12-02); detalhes, evidências e histórico em `development.md` (§50, §79, §80). A árvore abaixo lista os componentes principais, não todos os arquivos.

## 44.1 Componentes existentes

```text
src/CapParse/
├── App.xaml.cs            composição e ciclo de vida (OnStartup/OnExit),
│                          tray (WinForms NotifyIcon + TrayMenu), hotkeys,
│                          StartCapture (tradicional e ações diretas),
│                          núcleo de OCR compartilhado, ApplySettings
│                          (transação), toast, apresentação de primeira
│                          execução, Shortcuts/ShortcutsChanged
├── AppLifecycle.cs        AppLifecycle (Starting/Running/ShuttingDown) e
│                          StartupSequence (fim do startup)
├── SettingsWindow.xaml(.cs)  janela de configurações transacional: atalho
│                          de captura, Modo Direto (3 slots, política de
│                          salvamento), tema
├── FirstRunWindow.xaml(.cs)  apresentação de primeira execução (`ui.md` §23):
│                          o que o app faz, como capturar (ShortcutStatus) e a
│                          escolha Tradicional / Direto / Agora não, com o
│                          cartão do resultado real
├── MainWindow.xaml(.cs)   janela principal = view do resultado: status,
│                          barra de progresso (indeterminada, apenas em
│                          Processing, M14), texto reconhecido, Copiar texto /
│                          Copiar imagem / Salvar imagem, histórico, botão de
│                          Configurações na linha de título (mesma entrada do
│                          tray: `ShowSettings`); tamanho preferido e mínimo
│                          ajustados à área de trabalho (`FitToWorkArea`)
├── Capture/
│   ├── ScreenCapture.cs       GDI BitBlt do desktop virtual
│   ├── DesktopCapture.cs      captura completa do desktop virtual
│   ├── CaptureResult.cs       imagem capturada em memória (disponível p/ crop)
│   ├── CaptureCropper.cs      crop da seleção em coordenadas físicas
│   ├── SelectionGeometry.cs   validação/conversão da seleção
│   └── CaptureCoordinator.cs  StartCapture() — entrada única do fluxo
├── UI/
│   ├── FrozenOverlaySession.cs  sessão de overlay congelado (1 janela/monitor;
│                          construção assíncrona `CreateAsync` sem bombeamento
│                          síncrono do Dispatcher, M14)
│   ├── MonitorOverlayWindow.cs  janela de overlay por monitor
│   ├── MonitorGeometry.cs       geometria dos monitores em coords. físicas
│   ├── Win32TextClipboard.cs    canal único de texto (CF_UNICODETEXT via Win32)
│   ├── OcrTextCopier.cs         copia o texto reconhecido (nunca vazio)
│   ├── ResultStatus.cs          linha de status do painel de resultado (por fase)
│   ├── ActionFeedback.cs        retorno inline das ações da janela principal
│   ├── LastCapture.cs           imagem + seleção da última captura com crop
│                                (cancelar a mantém, decisão D3)
│   ├── CenteredWrapPanel.cs     painel com quebra de linha que centraliza cada
│                                linha (ações da janela principal)
│   ├── DirectActionRunner.cs    ações do Modo Direto
│   ├── CaptureToastWindow.cs    toast próprio (apresentação única do resultado)
│   ├── TrayMenu.cs              menu da bandeja e estado do item "Capturar"
│   ├── IImageClipboard.cs       seam de clipboard de imagem (WpfImageClipboard)
│   ├── CropImageCopier.cs       crop → BitmapSource Bgra32 congelado c/ DPI → clipboard
│   ├── ICropImageSaveDialog.cs  seam do diálogo de salvar (WpfCropImageSaveDialog)
│   └── CropImageSaver.cs        crop → PNG c/ DPI no arquivo escolhido (diálogo padrão)
├── Platform/
│   ├── GlobalHotkey.cs        RegisterHotkey (registra a combinação
│   │                          configurada; Re-register libera a anterior)
│   ├── MonitorDiscovery.cs    EnumDisplayMonitors + DPI + GetEffectiveDpiForSelection
│   ├── StartupRegistry.cs     IStartupRegistry: Run (HKCU) real; arquivo do perfil isolado (só Debug)
│   ├── SingleInstanceGuard.cs mutex de instância única (CapParse.SingleInstance.v1)
│   ├── InstanceRestoreChannel.cs evento nomeado: segunda execução pede a janela (§29.2)
│   ├── InstanceHandoff.cs     decisão limitada da segunda execução (§29.2)
│   └── ForegroundHandoff.cs   segunda execução repassa o foreground à instância (§29.2)
├── Configuration/
│   ├── HotkeySetting.cs       valor persistido (modificadores + tecla virtual),
│   │                          validação e exibição
│   ├── HotkeyRecovery.cs      cadeia de recuperação (solicitada → anterior → padrão)
│   ├── AppSettings.cs         valores das configurações
│   ├── SettingsDocument.cs    formato do arquivo (edição sem perda)
│   ├── SettingsStore.cs       %LOCALAPPDATA%\CapParse\settings.json
│   ├── SettingsFileSystem.cs  operações de arquivo do SettingsStore
│   ├── SettingsSession.cs     configurações em vigor e edição pendente
│   ├── SettingsLocation.cs    qual arquivo usar (perfil isolado só em Debug)
│   ├── SettingsValidation.cs  validação das configurações ao salvar
│   ├── HotkeyRecording.cs     suspensão dos atalhos durante a gravação
│   ├── HotkeySlots.cs / HotkeyTransaction.cs / CaptureHotkeyCoordinator.cs /
│   │   DirectHotkeyApplier.cs  ids, decisões por modo, registro e rollback
│   ├── StartupHotkeys.cs      registro do startup, sem UI, no máximo um aviso
│   ├── ShortcutStatus.cs      os atalhos em vigor e seus textos (fonte única)
│   ├── FirstRunMode.cs        aplica a escolha da primeira execução
│   ├── WindowsStartupManager.cs  dono da entrada de inicialização do Windows
│   ├── StartWithWindows.cs    preferência × entrada: transação, reconciliação, escolhas
│   └── SettingsNotice.cs      textos dos avisos
└── OCR/
    ├── IOcrEngine.cs          contrato Image → OcrResult
    ├── ImageData.cs           wrapper do Bitmap do consumidor (não descarta)
    ├── OcrOptions.cs          sem campos no V0.1
    ├── OcrResult.cs / OcrBlock.cs
    ├── RapidOcrEngine.cs      RapidOcrNet 4.2.0 + PP-OCRv6 Small, local
    ├── OcrCoordinator.cs      criação lazy do engine (thread pool), serialização,
    │                          dispose no encerramento
    ├── OcrRunState.cs         estado explícito das execuções (Idle/Processing/
    │                          Succeeded/NoText/Failed) com ids de execução
    └── OcrHistory.cs          histórico em memória da sessão (imutável, limitado)
```

Modelos: `models/v6/` no repositório (3 arquivos, SHA256 verificados) + classificador v5 do pacote RapidOcrNet; `build/OcrModels.targets` copia para a saída de build/publish.

## 44.2 Documentado mas AINDA NÃO existente

- As iniciativas de §45 (HDR, conversão para planilha) e os itens de "futuro" de `product.md`/`ui.md` §24.
- Os atalhos pós-seleção (`ui.md` §22), a apresentação de primeira execução, o indicador de processamento e o diálogo de erro com retry, antes listados aqui, **existem** (Modo Direto V0.3 e M14).

---

# 45. Iniciativas futuras a investigar

Possibilidades futuras cuja arquitetura e viabilidade ainda precisam ser investigadas. Nenhuma delas possui design definido, dependência escolhida ou código implementado.

## 45.1 HDR Capture & Tone Mapping

- opção futura para preservar HDR quando tecnicamente suportado;
- conversão HDR → SDR quando a preservação estiver desativada;
- investigação do código-fonte do ShareX-HDR como referência;
- análise da API de captura (a captura atual usa GDI `BitBlt`, que não preserva dados HDR — não presumir recuperação de dados perdidos) e dos formatos de pixel disponíveis;
- opções futuras de tone mapping, content peak e SDR paper white;
- avaliação de processamento por CPU, GPU ou modo automático;
- critérios de qualidade visual, compatibilidade e desempenho.

A solução só entrará no pipeline de produção após validação em protótipo isolado.

## 45.2 Spreadsheet Conversion

- extração de tabelas de capturas;
- conversão e exportação para formatos de planilha;
- preferências futuras em uma seção específica de configurações;
- formatos de saída, tratamento de cabeçalhos e estrutura de colunas ainda precisam ser definidos.

Nenhuma dependência ou código deve ser adicionado antes de um milestone dedicado.

---

# 46. Tema visual (V0.2)

Fundação visual da V0.2 (detalhes de sessão em `development.md` §51).

## 46.1 Fronteiras

- **Preferência** (`Configuration/ThemePreference`: `System`, `Light`, `Dark`) é o que o usuário escolhe e o que é persistido no `settings.json`.
- **Estado resolvido** (`Themes/ResolvedTheme`: `Light`, `Dark`) é o que a interface efetivamente usa; uma preferência `System` resolve-se conforme a preferência de aplicativos do Windows.
- A resolução é pura e isolada em `Themes/ThemeResolver`: a fonte do tema do sistema é injetada (`Func<ResolvedTheme>`), e a implementação real (`Themes/WindowsSystemTheme`) lê `HKCU\...\Themes\Personalize\AppsUseLightTheme` com fallback seguro (chave ausente, valor inválido ou exceção → claro).
- **Mecanismo único de tema:** o `App` cria um `Themes/ThemeService` e é o único dono da troca do dicionário de tokens em `Application.Resources.MergedDictionaries`. Não existe segundo mecanismo (nenhuma janela, serviço ou biblioteca muda o tema sozinha).
- **Tokens semânticos centralizados:** `Themes/Theme.Light.xaml` e `Themes/Theme.Dark.xaml` definem exatamente as mesmas chaves (background, superfícies, bordas, texto, acento, estados, foco). As janelas referenciam o significado (p. ex. `TextSecondaryBrush`), nunca valores de cor literais. Não criar paletas por janela nem dicionários de tema adicionais.
- Decisão de estilização: recursos WPF locais, sem biblioteca externa (`development.md` §51.2).
- **Estilos de controle compartilhados** (beta.6, M-UX0): `Themes/Controls.xaml` é a definição única dos estilos comuns às janelas — `ButtonTemplate`, o estilo implícito de `Button`, `AccentButtonStyle`, `ListBoxItemTemplate`, o estilo implícito de `ListBoxItem`, `PaneHeaderStyle` e, desde a M-UX2, o interruptor com o estado escrito (`SwitchTemplate`/`SwitchStyle`, usado nas Configurações e, desde a M-UX3, na primeira execução, que substituiu o antigo `ToggleSwitchStyle`) e o botão de opção (`OptionRadioTemplate`/`OptionRadioStyle`) —, construídos só sobre os tokens (`DynamicResource`). Não é um dicionário de tema: não define cores. Cada janela (`MainWindow`, `SettingsWindow`, `FirstRunWindow`) o incorpora no próprio `Window.Resources`, e não no `App.xaml`, de propósito: os estilos implícitos mantêm o escopo de janela (não alcançam janelas que não o incorporam, como o toast e o overlay), o `ThemeService` continua sendo o único a mexer em `Application.Resources` e as janelas carregam também sob o `Application` simples dos testes. Estilos próprios de uma janela ficam na janela (por exemplo, o template de `ListBox` da lista do histórico, na `MainWindow`, e os estilos de cartão e de texto das Configurações).

## 46.2 Regras

- O tema é aplicado no `OnStartup`, antes de qualquer janela existir; nenhuma janela é exibida com cores não resolvidas.
- A troca de preferência substitui o dicionário anterior (nunca dois dicionários de tema coexistem) e re-estiliza ao vivo as janelas que consomem os tokens, sem reinício.
- A preferência persistida ausente (arquivo legado) ou inválida resolve para `System` / claro, respectivamente, sem invalidar o restante do arquivo de configurações.
- O tema não depende de rede nem de serviço externo (local-first).
