using CapParse.OCR;

namespace CapParse.UI;

/// <summary>
/// The status line of the main window's result pane, for each phase of the
/// current run. Pure, so every message is testable without the window.
///
/// The line describes only the run: how to start a capture is the hint
/// under the title (<see cref="CapParse.Configuration.ShortcutStatus"/>),
/// which knows the shortcuts and the mode in force — repeating it here
/// would also contradict it in the direct mode, where the tray's capture is
/// off. When the run produced no text but an image remains, the line says
/// so: it is why "Copiar texto" is off while the image actions are on.
/// </summary>
public static class ResultStatus
{
    public const string Idle = "Ainda não há resultado.";

    public const string Processing = "Reconhecendo a região selecionada…";

    // The same sentences as the direct mode's feedback (DirectActionRunner):
    // one outcome, one wording, wherever it is reported.
    public const string NoText = "Nenhum texto foi reconhecido nesta região.";

    public const string Failed = "Não foi possível reconhecer o texto na região capturada.";

    public const string ImageStillAvailable = "A imagem continua disponível para copiar ou salvar.";

    /// <summary>
    /// The status line for <paramref name="phase"/>, or null when the pane
    /// shows the recognized text instead (<see cref="OcrPhase.Succeeded"/>).
    /// </summary>
    public static string? For(OcrPhase phase, bool hasImage) => phase switch
    {
        OcrPhase.Idle => Idle,
        OcrPhase.Processing => Processing,
        OcrPhase.NoText => WithImage(NoText, hasImage),
        OcrPhase.Failed => WithImage(Failed, hasImage),
        OcrPhase.Succeeded => null,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, null)
    };

    private static string WithImage(string message, bool hasImage)
        => hasImage ? message + " " + ImageStillAvailable : message;
}
