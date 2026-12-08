using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace CapParse.UI;

/// <summary>
/// The inline feedback slots under the main window's action buttons. Each
/// slot describes the last attempt of its own action: it is cleared when the
/// action starts again, so an earlier success never stands next to a
/// failure. The clipboard holds one thing at a time, so the clipboard slots
/// are exclusive: a successful copy clears the others — "Texto copiado!"
/// never stays visible after an image replaced the text. A slot outside
/// that set (the saved file) is independent.
/// </summary>
public sealed class ActionFeedback
{
    private readonly TextBlock[] _clipboardSlots;

    public ActionFeedback(params TextBlock[] clipboardSlots)
    {
        ArgumentNullException.ThrowIfNull(clipboardSlots);
        _clipboardSlots = clipboardSlots;
    }

    /// <summary>Shows <paramref name="message"/> in <paramref name="slot"/>.</summary>
    public void Show(TextBlock slot, string message)
    {
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentException.ThrowIfNullOrEmpty(message);

        if (Array.IndexOf(_clipboardSlots, slot) >= 0)
        {
            foreach (var other in _clipboardSlots)
            {
                if (other != slot)
                {
                    other.Text = string.Empty;
                }
            }
        }

        slot.Text = message;
        Announce(slot);
    }

    public static void Clear(TextBlock slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        slot.Text = string.Empty;
    }

    // The slots are polite live regions (MainWindow.xaml): a screen reader
    // announces the message only when told the region changed.
    internal static void Announce(TextBlock region)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
        {
            return;
        }

        var peer = UIElementAutomationPeer.FromElement(region)
                   ?? UIElementAutomationPeer.CreatePeerForElement(region);
        peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
