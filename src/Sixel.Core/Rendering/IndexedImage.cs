namespace Sixel.Core.Rendering;

/// <summary>
/// Изображение с индексированными цветами: то, что непосредственно кодируется в Sixel.
/// </summary>
public sealed class IndexedImage
{
    public const int BandHeight = 6;

    private readonly byte[] _indices;

    public IndexedImage(int width, int height, ReadOnlySpan<byte> indices, Palette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Ширина должна быть положительной.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Высота должна быть положительной.");
        }

        if (width > int.MaxValue / height)
        {
            throw new ArgumentException("Размеры изображения слишком велики.", nameof(width));
        }

        if (indices.Length != width * height)
        {
            throw new ArgumentException(
                $"Ожидалось {width * height} индексов, получено {indices.Length}.",
                nameof(indices));
        }

        for (var i = 0; i < indices.Length; i++)
        {
            if (indices[i] >= palette.Count)
            {
                throw new ArgumentException(
                    $"Индекс {indices[i]} в позиции {i} выходит за границы палитры ({palette.Count}).",
                    nameof(indices));
            }
        }

        Width = width;
        Height = height;
        Palette = palette;
        _indices = indices.ToArray();
    }

    public int Width { get; }

    public int Height { get; }

    public Palette Palette { get; }

    public ReadOnlyMemory<byte> Indices => _indices;

    public int BandCount => (Height + BandHeight - 1) / BandHeight;

    /// <summary>
    /// Возвращает band — горизонтальную полосу высотой до 6 пикселей. Это
    /// промежуточное представление, с которым работает энкодер.
    /// </summary>
    public Band GetBand(int bandIndex)
    {
        if ((uint)bandIndex >= (uint)BandCount)
        {
            throw new ArgumentOutOfRangeException(nameof(bandIndex), bandIndex, "Нет такого band.");
        }

        var startRow = bandIndex * BandHeight;
        var rowCount = Math.Min(BandHeight, Height - startRow);
        var slice = _indices.AsMemory(startRow * Width, rowCount * Width);
        return new Band(startRow, rowCount, Width, slice);
    }
}
