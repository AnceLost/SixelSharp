namespace Sixel.Core.Rendering;

/// <summary>
/// Одна горизонтальная полоса Sixel: до 6 строк пикселей. В Sixel каждый столбец
/// кодируется 6-битной маской, поэтому естественная единица работы — band.
/// </summary>
public readonly struct Band
{
    private readonly ReadOnlyMemory<byte> _indices;

    internal Band(int startRow, int rowCount, int width, ReadOnlyMemory<byte> indices)
    {
        StartRow = startRow;
        RowCount = rowCount;
        Width = width;
        _indices = indices;
    }

    /// <summary>Номер первой строки band'а в исходном изображении.</summary>
    public int StartRow { get; }

    /// <summary>Количество строк в band'е (последний может быть неполным: 1..6).</summary>
    public int RowCount { get; }

    public int Width { get; }

    /// <summary>Индексы палитры, построчно, длина <c>Width * RowCount</c>.</summary>
    public ReadOnlySpan<byte> Indices => _indices.Span;

    /// <summary>Индекс цвета в позиции (x, row) внутри band'а.</summary>
    public byte GetIndex(int x, int row) => Indices[(row * Width) + x];

    /// <summary>
    /// 6-битная маска столбца для заданного цвета: bit 0 — верхняя строка,
    /// bit 5 — нижняя. Значение char'а данных — <c>0x3F + Mask</c>.
    /// </summary>
    public byte GetMask(int x, byte colorIndex)
    {
        var mask = 0;
        for (var row = 0; row < RowCount; row++)
        {
            if (GetIndex(x, row) == colorIndex)
            {
                mask |= 1 << row;
            }
        }

        return (byte)mask;
    }
}
