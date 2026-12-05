using SixLabors.ImageSharp;
using Sixel.Core;
using Sixel.Core.Rendering;
using CoreRgba32 = Sixel.Core.Rendering.Rgba32;

namespace Sixel.Core.Tests;

internal static class TestImages
{
    public static string SamplesDirectory => Path.Combine(AppContext.BaseDirectory, "samples");

    public static string SamplePath(string name) => Path.Combine(SamplesDirectory, name);

    public static RgbaImage Load(string path)
    {
        using var image = Image.Load<SixLabors.ImageSharp.PixelFormats.Rgba32>(path);
        var pixels = new CoreRgba32[image.Width * image.Height];

        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                var offset = y * image.Width;
                for (var x = 0; x < row.Length; x++)
                {
                    var pixel = row[x];
                    pixels[offset + x] = new CoreRgba32(pixel.R, pixel.G, pixel.B, pixel.A);
                }
            }
        });

        return new RgbaImage(image.Width, image.Height, pixels);
    }

    public static RgbaImage Solid(int width, int height, Rgba32 color)
    {
        var pixels = new Rgba32[width * height];
        Array.Fill(pixels, color);
        return new RgbaImage(width, height, pixels);
    }
}
