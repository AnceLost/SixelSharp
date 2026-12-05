using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Sixel.Core;
using Sixel.Core.Rendering;

namespace Sixel.Core.Benchmarks;

public static class Program
{
    public static void Main(string[] args) => BenchmarkRunner.Run<EncoderBenchmarks>(args: args);
}

[MemoryDiagnoser]
public class EncoderBenchmarks
{
    private RgbaImage _image256 = null!;
    private RgbaImage _image800 = null!;

    [GlobalSetup]
    public void Setup()
    {
        _image256 = CreateImage(256, 256);
        _image800 = CreateImage(800, 800);
    }

    [Benchmark(Baseline = true)]
    public byte[] EncodeSmall256ColorsDither() => Encode(_image256);

    [Benchmark]
    public byte[] EncodeSmall64ColorsDither() => Encode(_image256, 64, true);

    [Benchmark]
    public byte[] EncodeSmall256ColorsNoDither() => Encode(_image256, 256, false);

    [Benchmark]
    public byte[] EncodeLarge256ColorsDither() => Encode(_image800);

    private static byte[] Encode(RgbaImage image, int colors = 256, bool dither = true)
    {
        var encoder = new SixelEncoder(new SixelEncoderOptions
        {
            MaxColors = colors,
            Dither = dither,
        });
        return encoder.Encode(image);
    }

    private static RgbaImage CreateImage(int width, int height)
    {
        var pixels = new Rgba32[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var r = (byte)(255 * x / Math.Max(1, width - 1));
                var g = (byte)(255 * y / Math.Max(1, height - 1));
                var dx = x - (width / 2);
                var dy = y - (height / 2);
                var radius = Math.Sqrt((dx * dx) + (dy * dy));
                var b = (byte)Math.Clamp(255 - (radius * 0.7), 0, 255);
                pixels[(y * width) + x] = new Rgba32(r, g, b);
            }
        }

        return new RgbaImage(width, height, pixels);
    }
}
