using Sixel.Cli.Common;

namespace Sixel.Cli.Tests;

public class ImageSizerTests
{
    [Fact]
    public void NoLimits_KeepsSize()
    {
        Assert.Equal(new ImageSize(100, 50), ImageSizer.Fit(100, 50, null, null));
    }

    [Fact]
    public void FitsInsideBox_PreservingAspectRatio()
    {
        Assert.Equal(new ImageSize(800, 400), ImageSizer.Fit(1600, 800, 800, 800));
        Assert.Equal(new ImageSize(400, 800), ImageSizer.Fit(800, 1600, 800, 800));
    }

    [Fact]
    public void DoesNotUpscale()
    {
        Assert.Equal(new ImageSize(40, 20), ImageSizer.Fit(40, 20, 800, 800));
    }

    [Fact]
    public void SingleDimensionLimit_IsRespected()
    {
        Assert.Equal(new ImageSize(320, 240), ImageSizer.Fit(640, 480, 320, null));
        Assert.Equal(new ImageSize(320, 240), ImageSizer.Fit(640, 480, null, 240));
    }

    [Fact]
    public void TinyImage_StaysAtLeastOnePixel()
    {
        var result = ImageSizer.Fit(1000, 1, 10, 10);
        Assert.Equal(10, result.Width);
        Assert.Equal(1, result.Height);
    }

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ImageSizer.Fit(0, 10, null, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ImageSizer.Fit(10, 10, 0, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ImageSizer.Fit(10, 10, null, -1));
    }
}
