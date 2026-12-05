using System.Text;
using Sixel.Core;
using Sixel.Core.Rendering;

namespace Sixel.Core.Tests;

public class EncoderTests
{
    private static readonly byte[] Header = [0x1B, 0x50, 0x71];
    private static readonly byte[] Terminator = [0x1B, 0x5C];

    [Fact]
    public void Stream_StartsWithDcsAndEndsWithSt_NoTrailingNewline()
    {
        var image = TestImages.Solid(4, 4, new Rgba32(10, 20, 30));

        var output = new SixelEncoder().Encode(image);

        Assert.True(output.AsSpan().StartsWith(Header));
        Assert.True(output.AsSpan().EndsWith(Terminator));
        Assert.NotEqual((byte)'\n', output[^1]);
    }

    [Fact]
    public void RasterAttributes_ContainWidthAndHeight()
    {
        var image = TestImages.Solid(7, 5, new Rgba32(1, 2, 3));

        var output = new SixelEncoder().Encode(image);
        var text = System.Text.Encoding.ASCII.GetString(output);

        Assert.Contains("\"1;1;7;5", text);
    }

    [Fact]
    public void RasterAttributes_CanBeDisabled()
    {
        var image = TestImages.Solid(7, 5, new Rgba32(1, 2, 3));

        var output = new SixelEncoder(new SixelEncoderOptions
        {
            WriteRasterAttributes = false,
        }).Encode(image);
        var text = System.Text.Encoding.ASCII.GetString(output);

        Assert.Equal("\u001bPq", text[..3]);
        Assert.DoesNotContain("\"1;1;", text);
    }

    [Fact]
    public void OnlyPrintableBytesExceptEscape()
    {
        var image = TestImages.Load(TestImages.SamplePath("gradient.png"));

        var output = new SixelEncoder().Encode(image);

        foreach (var value in output)
        {
            if (value == 0x1B)
            {
                continue;
            }

            Assert.InRange(value, 0x20, 0x7E);
        }
    }

    [Fact]
    public void IndexedEncoding_ProducesExpectedBytes()
    {
        var palette = new Palette([
            new RgbColor(255, 0, 0),
            new RgbColor(0, 0, 255),
        ]);
        byte[] indices = [0, 1, 0, 1];
        var image = new IndexedImage(2, 2, indices, palette);

        using var stream = new MemoryStream();
        new SixelEncoder().Encode(image, stream);
        var text = System.Text.Encoding.ASCII.GetString(stream.ToArray());

        Assert.Equal(
            "\u001bPq\"1;1;2;2#0;2;100;0;0#1;2;0;0;100#0B$#1?B\u001b\\",
            text);
    }

    [Fact]
    public void Rle_IsUsedForRepeatedColumns()
    {
        var palette = new Palette([new RgbColor(255, 255, 255)]);
        var image = new IndexedImage(10, 6, new byte[60], palette);

        using var stream = new MemoryStream();
        new SixelEncoder().Encode(image, stream);
        var text = System.Text.Encoding.ASCII.GetString(stream.ToArray());

        Assert.Contains("#0!10~", text);
    }

    [Fact]
    public void MultipleBands_UseDashSeparatorAndPartialLastBand()
    {
        var palette = new Palette([new RgbColor(255, 255, 255)]);
        var image = new IndexedImage(3, 7, new byte[21], palette);

        using var stream = new MemoryStream();
        new SixelEncoder().Encode(image, stream);
        var text = System.Text.Encoding.ASCII.GetString(stream.ToArray());

        // 7 строк = band 6 + band 1: ровно один '-' между ними.
        Assert.Equal(1, text.Count(character => character == '-'));
        // Последний band — одна строка: маска bit 0 => '@'. Три повтора
        // короче RLE-формы, поэтому ожидаем литералы.
        Assert.Contains("#0@@@", text);
    }

    [Fact]
    public void PaletteValues_ArePercentages()
    {
        var palette = new Palette([new RgbColor(255, 128, 0)]);
        var image = new IndexedImage(1, 1, new byte[] { 0 }, palette);

        var text = System.Text.Encoding.ASCII.GetString(new SixelEncoder().Encode(image));

        Assert.Contains("#0;2;100;50;0", text);
    }

    [Fact]
    public void TransparentPixels_AreCompositedOnBlack()
    {
        var image = TestImages.Solid(4, 4, new Rgba32(255, 255, 255, 0));

        var output = new SixelEncoder().Encode(image);
        var text = System.Text.Encoding.ASCII.GetString(output);

        Assert.Contains("#0;2;0;0;0", text);
    }

    [Fact]
    public void Encoding_IsDeterministic()
    {
        var image = TestImages.Load(TestImages.SamplePath("gradient.png"));
        var encoder = new SixelEncoder();

        Assert.Equal(encoder.Encode(image), encoder.Encode(image));
    }

    [Fact]
    public void InvalidMaxColors_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SixelEncoder(new SixelEncoderOptions { MaxColors = 257 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SixelEncoder(new SixelEncoderOptions { MaxColors = 0 }));
    }

    [Fact]
    public void IndexedImage_RejectsOutOfRangeIndices()
    {
        var palette = new Palette([new RgbColor(0, 0, 0)]);

        Assert.Throws<ArgumentException>(() =>
            new IndexedImage(1, 1, new byte[] { 1 }, palette));
    }

    [Fact]
    public void Palette_RejectsMoreThan256Colors()
    {
        var colors = new RgbColor[257];
        Assert.Throws<ArgumentException>(() => new Palette(colors));
    }
}
