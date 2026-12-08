using System.Windows;
using System.Windows.Controls;
using CapParse.OCR;
using CapParse.Platform;
using CapParse.UI;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace CapParse;

/// <summary>
/// Interaction logic for MainWindow.xaml. The window is a view of the
/// application's <see cref="OcrRunState"/> (the current result) and of its
/// <see cref="OcrHistory"/> (previous results): it refreshes itself whenever
/// the app publishes a state change (always on the UI thread) and offers the
/// explicit copy actions. It owns no capture or OCR logic of its own.
///
/// The current result and the history are presented independently: selecting
/// a history entry only updates the history view and never changes
/// <see cref="App.LastOcrResult"/>, <see cref="App.OcrState"/> or the run
/// state.
/// </summary>
public partial class MainWindow : Window
{
    private readonly OcrTextCopier _copier;
    private readonly CropImageCopier _imageCopier;
    private readonly CropImageSaver _imageSaver;
    private readonly ActionFeedback _feedback;

    public MainWindow()
        : this(new Win32TextClipboard(), new WpfImageClipboard(), new WpfCropImageSaveDialog())
    {
    }

    /// <summary>
    /// Creates the window with explicit clipboards and save dialog, so
    /// tests can substitute fakes. <paramref name="textClipboard"/> is
    /// the application's single text-clipboard channel (the raw Win32
    /// writer in production, a fake in tests).
    /// </summary>
    public MainWindow(
        IRawTextClipboardWriter textClipboard,
        IImageClipboard imageClipboard,
        ICropImageSaveDialog saveDialog)
    {
        _copier = new OcrTextCopier(textClipboard);
        _imageCopier = new CropImageCopier(imageClipboard);
        _imageSaver = new CropImageSaver(saveDialog);
        InitializeComponent();
        _feedback = new ActionFeedback(CopyFeedback, ImageCopyFeedback, HistoryCopyFeedback);

        // The preferred size (and the minimum that keeps both panes usable)
        // never exceeds the screen: on a small or highly scaled display the
        // window opens fitted to the work area instead of past its edges.
        var size = FitToWorkArea(
            new WindowSize(Width, Height, MinWidth, MinHeight),
            SystemParameters.WorkArea.Size);
        MinWidth = size.MinWidth;
        MinHeight = size.MinHeight;
        Width = size.Width;
        Height = size.Height;

        var app = (App)Application.Current;
        app.OcrStateChanged += OnOcrStateChanged;
        app.ShortcutsChanged += (_, _) => RefreshHint();
        Refresh();
        RefreshHint();
        RefreshSettingsNotice();
    }

    private void OnOcrStateChanged(object? sender, EventArgs e)
        => Refresh();

    /// <summary>The window's size and its minimum, in DIPs.</summary>
    internal readonly record struct WindowSize(double Width, double Height, double MinWidth, double MinHeight);

    /// <summary>
    /// <paramref name="preferred"/> fitted to <paramref name="workArea"/>:
    /// no dimension — the minimum included — is larger than the work area,
    /// so the window can always be shown whole and resized within the
    /// screen. Pure, so it is testable without a desktop session.
    /// </summary>
    internal static WindowSize FitToWorkArea(WindowSize preferred, System.Windows.Size workArea)
    {
        var minWidth = Math.Min(preferred.MinWidth, workArea.Width);
        var minHeight = Math.Min(preferred.MinHeight, workArea.Height);
        return new WindowSize(
            Math.Clamp(preferred.Width, minWidth, workArea.Width),
            Math.Clamp(preferred.Height, minHeight, workArea.Height),
            minWidth,
            minHeight);
    }

    /// <summary>
    /// Shows the application's settings notice. Separate from
    /// <see cref="Refresh"/> so it never clears the copy feedback.
    /// </summary>
    internal void RefreshSettingsNotice()
    {
        var notice = ((App)Application.Current).SettingsNoticeText;
        SettingsNoticeText.Text = notice ?? string.Empty;
        SettingsNoticeText.Visibility = notice is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Refresh()
    {
        RefreshOcrState();
        RefreshHistory();
    }

    /// <summary>
    /// Shows how a capture can be started with the shortcuts in force (see
    /// <see cref="CapParse.Configuration.ShortcutStatus"/>). Called when the
    /// window is created and whenever the application raises
    /// <see cref="App.ShortcutsChanged"/> — not on OCR state changes, so a
    /// shortcut change never clears the copy feedback.
    /// </summary>
    private void RefreshHint()
        => HintText.Text = ((App)Application.Current).Shortcuts.MainWindowHint;

    private void RefreshOcrState()
    {
        var app = ((App)Application.Current);
        var state = app.OcrState;

        // A new run clears any "Copied" feedback from the previous one.
        ActionFeedback.Clear(CopyFeedback);
        ActionFeedback.Clear(ImageCopyFeedback);
        ActionFeedback.Clear(ImageSaveFeedback);

        // The image buttons follow the last crop, not the OCR phase: a
        // capture without recognized text (or a failed recognition) still
        // leaves an image to copy or save, and a cancelled capture keeps
        // the previous one (decision D3, see LastCapture).
        var hasImage = app.LastCrop is not null;
        CopyImageButton.IsEnabled = hasImage;
        SaveImageButton.IsEnabled = hasImage;

        // The loading indicator is visible only while a recognition is in
        // flight (ui.md §9): it is the visual cue that the app is working
        // and not frozen.
        ProcessingBar.Visibility = state.Phase == OcrPhase.Processing
            ? Visibility.Visible
            : Visibility.Collapsed;

        // An image without text is a valid, empty result, not an error;
        // every phase but a success is a status line (see ResultStatus).
        if (ResultStatus.For(state.Phase, hasImage) is { } message)
        {
            ShowStatus(message);
            return;
        }

        StatusText.Visibility = Visibility.Collapsed;
        ResultText.Text = state.Text;
        ResultPanel.Visibility = Visibility.Visible;
        CopyButton.IsEnabled = true;
    }

    private void ShowStatus(string message)
    {
        var changed = StatusText.Text != message || StatusText.Visibility != Visibility.Visible;
        StatusText.Text = message;
        StatusText.Visibility = Visibility.Visible;
        ResultPanel.Visibility = Visibility.Collapsed;
        CopyButton.IsEnabled = false;

        if (changed)
        {
            ActionFeedback.Announce(StatusText);
        }
    }

    /// <summary>
    /// Rebuilds the history list from the app's <see cref="OcrHistory"/>.
    /// Called on the UI thread whenever the app publishes a state change,
    /// which is also when a new entry is recorded.
    /// </summary>
    private void RefreshHistory()
    {
        var history = ((App)Application.Current).History;

        // Resetting the source drops any stale selection after a refresh.
        HistoryList.ItemsSource = null;
        HistoryList.ItemsSource = history.Entries;
        HistoryList.IsEnabled = !history.IsEmpty;

        HistoryCopyFeedback.Text = string.Empty;
        UpdateHistorySelection();
    }

    private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => UpdateHistorySelection();

    /// <summary>
    /// Shows the selected history entry's full text (or the empty/placeholder
    /// message) and enables the copy action only when an entry is selected.
    /// This only updates the history view; it never touches the current
    /// result or the run state.
    /// </summary>
    private void UpdateHistorySelection()
    {
        var history = ((App)Application.Current).History;

        if (history.IsEmpty)
        {
            HistoryEmpty.Text = "Nenhum resultado anterior nesta sessão.";
            HistoryEmpty.Visibility = Visibility.Visible;
            HistoryText.Visibility = Visibility.Collapsed;
            HistoryCopyButton.IsEnabled = false;
            return;
        }

        if (HistoryList.SelectedItem is OcrHistoryEntry entry)
        {
            HistoryText.Text = entry.Text;
            HistoryText.Visibility = Visibility.Visible;
            HistoryEmpty.Visibility = Visibility.Collapsed;
            HistoryCopyButton.IsEnabled = true;
        }
        else
        {
            HistoryEmpty.Text = "Selecione um resultado para ver o texto completo.";
            HistoryEmpty.Visibility = Visibility.Visible;
            HistoryText.Visibility = Visibility.Collapsed;
            HistoryCopyButton.IsEnabled = false;
        }
    }

    private void CopyText_Click(object sender, RoutedEventArgs e)
    {
        ActionFeedback.Clear(CopyFeedback);
        var outcome = _copier.TryCopy(((App)Application.Current).OcrState);

        if (outcome.Succeeded)
        {
            _feedback.Show(CopyFeedback, "Texto copiado!");
            return;
        }

        MessageBox.Show(this, outcome.Message, "CapParse",
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void CopyImage_Click(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        var crop = app.LastCrop;

        // Tag the clipboard image with the effective DPI of the monitor the
        // selection came from, so DPI-aware applications paste it at its
        // on-screen size. 96 when the selection is unknown.
        var dpi = app.LastSelection is { } selection
            ? MonitorDiscovery.GetEffectiveDpiForSelection(selection)
            : 96;

        ActionFeedback.Clear(ImageCopyFeedback);
        var outcome = _imageCopier.TryCopy(crop, dpi);

        if (outcome.Succeeded)
        {
            _feedback.Show(ImageCopyFeedback, "Imagem copiada!");
            return;
        }

        MessageBox.Show(this, outcome.Message, "CapParse",
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void SaveImage_Click(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        var crop = app.LastCrop;

        // Same DPI convention as the clipboard copy: the effective DPI of
        // the monitor the selection came from, so the saved file carries
        // the same DPI tag. 96 when the selection is unknown.
        var dpi = app.LastSelection is { } selection
            ? MonitorDiscovery.GetEffectiveDpiForSelection(selection)
            : 96;

        ActionFeedback.Clear(ImageSaveFeedback);
        var outcome = _imageSaver.TrySave(crop, dpi);

        switch (outcome.Status)
        {
            case SaveImageStatus.Saved:
                _feedback.Show(ImageSaveFeedback, "Imagem salva!");
                break;

            // Canceling the dialog is a normal operation, not an error:
            // no file is written and nothing is reported.
            case SaveImageStatus.Canceled:
                break;

            case SaveImageStatus.Failed:
                MessageBox.Show(this, outcome.Message, "CapParse",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                break;
        }
    }

    private void HistoryCopy_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is not OcrHistoryEntry entry)
        {
            return;
        }

        ActionFeedback.Clear(HistoryCopyFeedback);
        var outcome = _copier.TryCopyText(entry.Text);

        if (outcome.Succeeded)
        {
            _feedback.Show(HistoryCopyFeedback, "Texto copiado!");
            return;
        }

        MessageBox.Show(this, outcome.Message, "CapParse",
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    /// <summary>
    /// Opens the settings window through the application's single entry
    /// point — the same call the tray menu makes — so both routes share
    /// the one-instance behavior (an open window is activated, never
    /// duplicated) and no second settings window can exist.
    /// </summary>
    private void SettingsButton_Click(object sender, RoutedEventArgs e)
        => ((App)Application.Current).ShowSettings();
}
