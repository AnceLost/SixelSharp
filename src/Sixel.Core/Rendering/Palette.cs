using System.Collections;

namespace Sixel.Core.Rendering;

/// <summary>
/// Палитра Sixel: не более 256 цветов. Индексы в потоке — позиции в этой палитре.
/// </summary>
public sealed class Palette : IReadOnlyList<RgbColor>
{
    public const int MaxColors = 256;

    private readonly RgbColor[] _colors;

    public Palette(ReadOnlySpan<RgbColor> colors)
    {
        if (colors.IsEmpty)
        {
            throw new ArgumentException("Палитра не может быть пустой.", nameof(colors));
        }

        if (colors.Length > MaxColors)
        {
            throw new ArgumentException(
                $"Sixel поддерживает не более {MaxColors} цветов, передано {colors.Length}.",
                nameof(colors));
        }

        _colors = colors.ToArray();
    }

    public int Count => _colors.Length;

    public RgbColor this[int index] => _colors[index];

    public ReadOnlySpan<RgbColor> Colors => _colors;

    public IEnumerator<RgbColor> GetEnumerator() => ((IEnumerable<RgbColor>)_colors).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => _colors.GetEnumerator();
}
