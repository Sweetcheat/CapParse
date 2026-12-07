using CapParse.Configuration;

namespace CapParse.Tests;

// How the application tells the user to capture once the direct mode is in
// force (beta.6 M-UX3): the tray's "Capturar" text says why it is
// unavailable, the direct mode with no working shortcut is detected (it
// offers the shortcut setup in the tray and in the first-run outcome), and
// the first-run outcome of a direct choice names the active shortcuts or
// what is missing. Pure logic over ShortcutStatus — no window, no hotkey.
public class DirectModeGuidanceTests
{
    private static readonly HotkeySetting CtrlAltT = new(3, 0x54);
    private static readonly HotkeySetting CtrlAltI = new(3, 0x49);

    private static ShortcutStatus Status(
        bool direct,
        bool pendingDirect = false,
        HotkeySetting? copyImage = null,
        HotkeySetting? copyText = null,
        Func<int, bool>? registered = null)
        => new(
            new AppSettings
            {
                DirectModeEnabled = direct,
                DirectCopyImageHotkey = copyImage,
                DirectCopyTextHotkey = copyText
            },
            pendingDirect,
            direct || pendingDirect ? null : HotkeySetting.Default,
            registered ?? (_ => true));

    // ------------------------------------------------------------------
    // The tray's "Capturar"
    // ------------------------------------------------------------------

    [Fact]
    public void TraditionalMode_ShowsThePlainCaptureItem_AndNoSetup()
    {
        var status = Status(direct: false);

        Assert.Equal("Capturar", status.TrayCaptureText);
        Assert.False(status.DirectModeNeedsShortcuts);
    }

    [Fact]
    public void DirectMode_WithAWorkingShortcut_SaysToUseTheShortcuts()
    {
        var status = Status(direct: true, copyText: CtrlAltT);

        Assert.False(status.TraditionalCaptureAllowed);
        Assert.Equal("Capturar — Modo Direto ativo: use os atalhos", status.TrayCaptureText);
        Assert.False(status.DirectModeNeedsShortcuts);
    }

    [Fact]
    public void DirectMode_WithoutShortcuts_SaysSo_AndNeedsSetup()
    {
        var status = Status(direct: true);

        Assert.Equal("Capturar — Modo Direto ativo, sem atalhos", status.TrayCaptureText);
        Assert.True(status.DirectModeNeedsShortcuts);
    }

    [Fact]
    public void DirectMode_WithShortcutsThatCouldNotBeRegistered_NeedsSetup()
    {
        // Configured is not enough: a shortcut another application owns
        // cannot start a capture.
        var status = Status(direct: true, copyText: CtrlAltT, registered: _ => false);

        Assert.True(status.DirectModeNeedsShortcuts);
        Assert.Empty(status.ActiveDirectShortcuts);
        Assert.Equal("Capturar — Modo Direto ativo, sem atalhos", status.TrayCaptureText);
    }

    [Fact]
    public void PendingDirectModeInTheSettings_SaysTheCaptureIsPaused_WithoutOfferingSetup()
    {
        // The committed mode is traditional: the settings window holds an
        // unsaved direct mode, which is not in force yet.
        var status = Status(direct: false, pendingDirect: true);

        Assert.False(status.TraditionalCaptureAllowed);
        Assert.Equal("Capturar — pausado enquanto o Modo Direto é editado", status.TrayCaptureText);
        Assert.False(status.DirectModeNeedsShortcuts);
    }

    // ------------------------------------------------------------------
    // The first-run outcome of a direct choice
    // ------------------------------------------------------------------

    [Fact]
    public void DirectGuidance_WithoutShortcuts_PointsAtDefiningOne()
    {
        var message = FirstRunMode.WithDirectGuidance("Modo Direto ativado.", Status(direct: true));

        Assert.Equal("Modo Direto ativado. Defina pelo menos um atalho para começar a capturar.", message);
    }

    [Fact]
    public void DirectGuidance_WithActiveShortcuts_NamesThem()
    {
        var status = Status(direct: true, copyImage: CtrlAltI, copyText: CtrlAltT);

        var message = FirstRunMode.WithDirectGuidance("O Modo Direto já está ativo.", status);

        Assert.Equal(
            $"O Modo Direto já está ativo. Atalhos: {CtrlAltI.DisplayString} — copiar imagem; " +
            $"{CtrlAltT.DisplayString} — OCR + copiar texto.",
            message);
    }

    [Fact]
    public void DirectGuidance_WithShortcutsThatCouldNotBeRegistered_PointsAtTheSettings()
    {
        var status = Status(direct: true, copyText: CtrlAltT, registered: _ => false);

        var message = FirstRunMode.WithDirectGuidance("Modo Direto ativado.", status);

        Assert.StartsWith("Modo Direto ativado. Nenhum atalho do Modo Direto pôde ser ativado", message);
        Assert.Contains("Configurações", message);
    }

    [Fact]
    public void DirectGuidance_WhenTheModeIsNotInForce_KeepsTheMessage()
    {
        // A refused or rejected direct choice: the traditional mode is
        // still in force and the message already says why.
        const string refused = "O Modo Direto não foi ativado. Motivo.";

        Assert.Equal(refused, FirstRunMode.WithDirectGuidance(refused, Status(direct: false)));
    }
}
