using System.Windows;
using Panel = System.Windows.Controls.Panel;
using Size = System.Windows.Size;

namespace CapParse.UI;

/// <summary>
/// A horizontal wrap panel that centers every line. A WrapPanel aligns its
/// lines to the left inside its own width, so when the main window's
/// actions wrap, centering the panel centers the block but leaves the
/// shorter second line ("Salvar imagem") under the first button.
/// </summary>
public sealed class CenteredWrapPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0.0;
        var height = 0.0;
        foreach (var line in Lines(availableSize.Width, child => child.Measure(availableSize)))
        {
            width = Math.Max(width, line.Width);
            height += line.Height;
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = 0.0;
        foreach (var line in Lines(finalSize.Width, null))
        {
            var left = Math.Max(0, (finalSize.Width - line.Width) / 2);
            for (var i = line.First; i < line.First + line.Count; i++)
            {
                var child = InternalChildren[i];
                child.Arrange(new Rect(left, top, child.DesiredSize.Width, line.Height));
                left += child.DesiredSize.Width;
            }

            top += line.Height;
        }

        return finalSize;
    }

    // Splits the children into lines that fit the width; a child wider than
    // the width gets a line of its own. Collapsed children measure to zero
    // and take no room.
    private IEnumerable<Line> Lines(double width, Action<UIElement>? measure)
    {
        var line = new Line(0, 0, 0, 0);
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            var child = InternalChildren[i];
            measure?.Invoke(child);
            var size = child.DesiredSize;

            if (line.Count > 0 && line.Width + size.Width > width)
            {
                yield return line;
                line = new Line(i, 0, 0, 0);
            }

            line = line with
            {
                Count = line.Count + 1,
                Width = line.Width + size.Width,
                Height = Math.Max(line.Height, size.Height)
            };
        }

        if (line.Count > 0)
        {
            yield return line;
        }
    }

    private readonly record struct Line(int First, int Count, double Width, double Height);
}
