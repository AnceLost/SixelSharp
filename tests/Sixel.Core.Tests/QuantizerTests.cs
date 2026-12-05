using Sixel.Core.Quantization;
using Sixel.Core.Rendering;

namespace Sixel.Core.Tests;

public class QuantizerTests
{
    [Fact]
    public void NeverExceedsRequestedColors()
    {
        var image = TestImages.Load(TestImages.SamplePath("gradient.png"));

        foreach (var colors in new[] { 2, 4, 16, 64, 256 })
        {
            var result = ColorQuantizer.Quantize(image, new QuantizationOptions
            {
                MaxColors = colors,
                Dither = true,
            });

            Assert.InRange(result.Palette.Count, 1, colors);
            foreach (var index in result.Indices.Span)
            {
                Assert.True(index < result.Palette.Count);
            }
        }
    }

    [Fact]
    public void TwoColorImage_IsRepresentedExactlyWithoutDithering()
    {
        var image = TestImages.Load(TestImages.SamplePath("two-colors.png"));

        var result = ColorQuantizer.Quantize(image, new QuantizationOptions
        {
            MaxColors = 2,
            Dither = false,
        });

        Assert.Equal(2, result.Palette.Count);
        Assert.Contains(result.Palette, color => color.R > color.B);
        Assert.Contains(result.Palette, color => color.B > color.R);
    }

    [Fact]
    public void SolidImage_HasSingleColorPalette()
    {
        var image = TestImages.Solid(32, 32, new Rgba32(12, 34, 56, 255));

        var result = ColorQuantizer.Quantize(image, new QuantizationOptions
        {
            MaxColors = 256,
            Dither = true,
        });

        Assert.Single(result.Palette);
        Assert.Equal(new RgbColor(12, 34, 56), result.Palette[0]);
        Assert.All(result.Indices.ToArray(), index => Assert.Equal(0, index));
    }

    [Fact]
    public void Dithering_IsDeterministic()
    {
        var image = TestImages.Load(TestImages.SamplePath("gradient.png"));
        var options = new QuantizationOptions { MaxColors = 16, Dither = true };

        var first = ColorQuantizer.Quantize(image, options);
        var second = ColorQuantizer.Quantize(image, options);

        Assert.Equal(first.Palette.ToArray(), second.Palette.ToArray());
        Assert.Equal(first.Indices.ToArray(), second.Indices.ToArray());
    }

    [Fact]
    public void DitheringAndNoDithering_ProduceDifferentIndexes()
    {
        var image = TestImages.Load(TestImages.SamplePath("gradient.png"));

        var dithered = ColorQuantizer.Quantize(image, new QuantizationOptions
        {
            MaxColors = 8,
            Dither = true,
        });
        var plain = ColorQuantizer.Quantize(image, new QuantizationOptions
        {
            MaxColors = 8,
            Dither = false,
        });

        Assert.Equal(dithered.Palette.ToArray(), plain.Palette.ToArray());
        Assert.NotEqual(dithered.Indices.ToArray(), plain.Indices.ToArray());
    }

    [Fact]
    public void FullyTransparentImage_CompositesToBlack()
    {
        var image = TestImages.Solid(8, 8, new Rgba32(255, 255, 255, 0));

        var result = ColorQuantizer.Quantize(image);

        Assert.Single(result.Palette);
        Assert.Equal(new RgbColor(0, 0, 0), result.Palette[0]);
    }

    [Fact]
    public void InvalidColorCount_Throws()
    {
        var image = TestImages.Solid(1, 1, new Rgba32(0, 0, 0));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ColorQuantizer.Quantize(image, new QuantizationOptions { MaxColors = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ColorQuantizer.Quantize(image, new QuantizationOptions { MaxColors = 257 }));
    }

    [Fact]
    public void OneColorOption_IsSupported()
    {
        var image = TestImages.Load(TestImages.SamplePath("parrot.png"));

        var result = ColorQuantizer.Quantize(image, new QuantizationOptions
        {
            MaxColors = 1,
            Dither = false,
        });

        Assert.Single(result.Palette);
    }
}
