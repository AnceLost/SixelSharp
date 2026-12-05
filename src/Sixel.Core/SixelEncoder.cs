using System.Buffers;
using Sixel.Core.Encoding;
using Sixel.Core.Quantization;
using Sixel.Core.Rendering;

namespace Sixel.Core;

/// <summary>
/// Публичная точка входа библиотеки: квантует RGBA-изображение и кодирует его
/// в Sixel-поток.
/// </summary>
public sealed class SixelEncoder
{
    private const byte Escape = 0x1B;
    private const byte Dcs = 0x50; // 'P'
    private const byte SixelIntroducer = 0x71; // 'q'
    private const byte StringTerminator = 0x5C; // '\'
    private const byte RasterAttributes = 0x22; // '"'
    private const byte ColorIntroducer = 0x23; // '#'
    private const byte Semicolon = 0x3B; // ';'
    private const byte CarriageReturn = 0x24; // '$'
    private const byte NextBand = 0x2D; // '-'
    private const byte EmptyColumn = 0x3F; // '?'
    private const byte PercentColorFormat = 2;

    public SixelEncoder(SixelEncoderOptions? options = null)
    {
        Options = options ?? new SixelEncoderOptions();
        Options.ToQuantizationOptions().Validate();
    }

    public SixelEncoderOptions Options { get; }

    /// <summary>
    /// Квантует изображение и возвращает готовый Sixel-поток.
    /// </summary>
    public byte[] Encode(RgbaImage image)
    {
        using var buffer = new MemoryStream();
        Encode(image, buffer);
        return buffer.ToArray();
    }

    /// <summary>Кодирует уже квантованное изображение и возвращает поток в памяти.</summary>
    public byte[] Encode(IndexedImage image)
    {
        using var buffer = new MemoryStream();
        Encode(image, buffer);
        return buffer.ToArray();
    }

    /// <summary>
    /// Квантует изображение и пишет Sixel-поток напрямую в <paramref name="output"/>.
    /// Метод ничего не пишет в поток, кроме байтов Sixel.
    /// </summary>
    public void Encode(RgbaImage image, Stream output)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(output);

        var indexed = ColorQuantizer.Quantize(image, Options.ToQuantizationOptions());
        Encode(indexed, output);
    }

    /// <summary>Кодирует уже квантованное изображение.</summary>
    public void Encode(IndexedImage image, Stream output)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(output);

        using var writer = new SixelStreamWriter(output);
        WriteHeader(writer, image.Width, image.Height);
        WritePalette(writer, image.Palette);
        WriteBands(writer, image);
        writer.WriteByte(Escape);
        writer.WriteByte(StringTerminator);
        writer.Flush();
    }

    /// <summary>Удобный статический вариант для одной картинки.</summary>
    public static byte[] EncodeImage(RgbaImage image, SixelEncoderOptions? options = null)
        => new SixelEncoder(options).Encode(image);

    private void WriteHeader(SixelStreamWriter writer, int width, int height)
    {
        writer.WriteByte(Escape);
        writer.WriteByte(Dcs);
        writer.WriteByte(SixelIntroducer);

        if (!Options.WriteRasterAttributes)
        {
            return;
        }

        // "Pan;Pad;Ph;Pv — соотношение сторон пикселя и размеры растра.
        writer.WriteByte(RasterAttributes);
        writer.WriteInt(1);
        writer.WriteByte(Semicolon);
        writer.WriteInt(1);
        writer.WriteByte(Semicolon);
        writer.WriteInt(width);
        writer.WriteByte(Semicolon);
        writer.WriteInt(height);
    }

    private static void WritePalette(SixelStreamWriter writer, Palette palette)
    {
        for (var i = 0; i < palette.Count; i++)
        {
            var color = palette[i];
            writer.WriteByte(ColorIntroducer);
            writer.WriteInt(i);
            writer.WriteByte(Semicolon);
            writer.WriteByte((byte)('0' + PercentColorFormat));
            writer.WriteByte(Semicolon);
            writer.WriteInt(RgbColor.ToPercent(color.R));
            writer.WriteByte(Semicolon);
            writer.WriteInt(RgbColor.ToPercent(color.G));
            writer.WriteByte(Semicolon);
            writer.WriteInt(RgbColor.ToPercent(color.B));
        }
    }

    private static void WriteBands(SixelStreamWriter writer, IndexedImage image)
    {
        var bandCount = image.BandCount;
        var paletteCount = image.Palette.Count;
        var occurrenceCapacity = checked(image.Width * IndexedImage.BandHeight);

        var headBuffer = ArrayPool<int>.Shared.Rent(paletteCount);
        var tailBuffer = ArrayPool<int>.Shared.Rent(paletteCount);
        var nextBuffer = ArrayPool<int>.Shared.Rent(occurrenceCapacity);
        var columnBuffer = ArrayPool<int>.Shared.Rent(occurrenceCapacity);
        var bitBuffer = ArrayPool<byte>.Shared.Rent(occurrenceCapacity);
        var runWriter = new SixelRunWriter(writer);
        Span<int> presentColors = stackalloc int[Palette.MaxColors];

        try
        {
            for (var bandIndex = 0; bandIndex < bandCount; bandIndex++)
            {
                Array.Fill(headBuffer, -1, 0, paletteCount);
                var band = image.GetBand(bandIndex);
                var occurrenceCount = 0;
                var indices = band.Indices;

                for (var x = 0; x < band.Width; x++)
                {
                    for (var row = 0; row < band.RowCount; row++)
                    {
                        var colorIndex = indices[(row * band.Width) + x];
                        var occurrence = occurrenceCount++;
                        columnBuffer[occurrence] = x;
                        bitBuffer[occurrence] = (byte)(1 << row);
                        nextBuffer[occurrence] = -1;

                        var head = headBuffer[colorIndex];
                        if (head < 0)
                        {
                            headBuffer[colorIndex] = occurrence;
                        }
                        else
                        {
                            nextBuffer[tailBuffer[colorIndex]] = occurrence;
                        }

                        tailBuffer[colorIndex] = occurrence;
                    }
                }

                var presentCount = 0;
                for (var color = 0; color < paletteCount; color++)
                {
                    if (headBuffer[color] >= 0)
                    {
                        presentColors[presentCount++] = color;
                    }
                }

                for (var i = 0; i < presentCount; i++)
                {
                    var color = presentColors[i];
                    writer.WriteByte(ColorIntroducer);
                    writer.WriteInt(color);
                    WriteColorColumns(
                        headBuffer[color],
                        nextBuffer,
                        columnBuffer,
                        bitBuffer,
                        runWriter);

                    if (i != presentCount - 1)
                    {
                        writer.WriteByte(CarriageReturn);
                    }
                }

                if (bandIndex != bandCount - 1)
                {
                    writer.WriteByte(NextBand);
                }
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(headBuffer);
            ArrayPool<int>.Shared.Return(tailBuffer);
            ArrayPool<int>.Shared.Return(nextBuffer);
            ArrayPool<int>.Shared.Return(columnBuffer);
            ArrayPool<byte>.Shared.Return(bitBuffer);
        }
    }

    private static void WriteColorColumns(
        int head,
        int[] nextBuffer,
        int[] columnBuffer,
        byte[] bitBuffer,
        SixelRunWriter runWriter)
    {
        var previousX = -1;
        var occurrence = head;

        while (occurrence >= 0)
        {
            var x = columnBuffer[occurrence];
            var mask = 0;

            do
            {
                mask |= bitBuffer[occurrence];
                occurrence = nextBuffer[occurrence];
            }
            while (occurrence >= 0 && columnBuffer[occurrence] == x);

            var gap = previousX < 0 ? x : x - previousX - 1;
            if (gap > 0)
            {
                runWriter.Add(EmptyColumn, gap);
            }

            runWriter.Add((byte)(EmptyColumn + mask));
            previousX = x;
        }

        runWriter.Flush();
    }
}
