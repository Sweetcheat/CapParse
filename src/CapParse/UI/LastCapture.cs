using System.Drawing;

namespace CapParse.UI;

/// <summary>
/// The image of the last capture that produced one, with its selection (the
/// selection gives the image its DPI when it is copied or saved). Owned by
/// the application, which disposes it on exit.
///
/// Only a capture that produced a crop replaces it. A cancelled selection,
/// one without area or one that could not be cropped means nothing happened
/// (decision D3): the previous image and selection stay, exactly as the
/// previous text does, so the user can still copy or save them.
/// </summary>
public sealed class LastCapture : IDisposable
{
    /// <summary>The image, or null when no capture has produced one.</summary>
    public Bitmap? Crop { get; private set; }

    /// <summary>The selection <see cref="Crop"/> was taken from, in virtual-desktop physical pixels.</summary>
    public Rectangle? Selection { get; private set; }

    /// <summary>
    /// Records the end of a capture session. Returns true when it produced a
    /// crop, which then replaces (and disposes) the previous one; false when
    /// it produced none and everything was kept.
    /// </summary>
    public bool Complete(Rectangle? selection, Bitmap? crop)
    {
        if (crop is null)
        {
            return false;
        }

        if (!ReferenceEquals(Crop, crop))
        {
            Crop?.Dispose();
        }

        Crop = crop;
        Selection = selection;
        return true;
    }

    public void Dispose()
    {
        Crop?.Dispose();
        Crop = null;
        Selection = null;
    }
}
