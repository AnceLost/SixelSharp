using Sixel.Core.Rendering;

namespace Sixel.Core.Quantization;

/// <summary>
/// Квантайзер: median cut для построения палитры и (опционально) дизеринг
/// Floyd–Steinberg при назначении индексов.
/// </summary>
public static class ColorQuantizer
{
    public static IndexedImage Quantize(RgbaImage image, QuantizationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        options ??= new QuantizationOptions();
        options.Validate();

        var histogram = BuildHistogram(image);
        var palette = MedianCut.BuildPalette(histogram, options.MaxColors);
        var lookup = new NearestColorLookup(palette);

        var indices = options.Dither
            ? FloydSteinbergDitherer.Map(image, palette, lookup)
            : MapWithoutDithering(image, lookup);

        return new IndexedImage(image.Width, image.Height, indices, palette);
    }

    private static ColorPoint[] BuildHistogram(RgbaImage image)
    {
        // 5 бит на канал: 32^3 = 32768 корзин. Этого достаточно для палитры
        // максимум в 256 цветов и позволяет не сортировать сотни тысяч пикселей.
        const int BucketCount = 32 * 32 * 32;
        var buckets = new HistogramBucket[BucketCount];
        var pixels = image.Pixels.Span;

        foreach (var pixel in pixels)
        {
            var color = pixel.CompositeOnBlack();
            var key = ((color.R >> 3) << 10) | ((color.G >> 3) << 5) | (color.B >> 3);
            ref var bucket = ref buckets[key];
            bucket.Count++;
            bucket.R += color.R;
            bucket.G += color.G;
            bucket.B += color.B;
        }

        var points = new List<ColorPoint>(Math.Min(BucketCount, image.Width * image.Height));
        for (var i = 0; i < buckets.Length; i++)
        {
            var bucket = buckets[i];
            if (bucket.Count == 0)
            {
                continue;
            }

            points.Add(new ColorPoint(
                (byte)((bucket.R + (bucket.Count / 2)) / bucket.Count),
                (byte)((bucket.G + (bucket.Count / 2)) / bucket.Count),
                (byte)((bucket.B + (bucket.Count / 2)) / bucket.Count),
                bucket.Count));
        }

        return points.ToArray();
    }

    private static byte[] MapWithoutDithering(RgbaImage image, NearestColorLookup lookup)
    {
        var indices = new byte[image.Width * image.Height];
        var pixels = image.Pixels.Span;

        for (var i = 0; i < pixels.Length; i++)
        {
            var color = pixels[i].CompositeOnBlack();
            indices[i] = lookup.Find(color.R, color.G, color.B);
        }

        return indices;
    }

    private struct HistogramBucket
    {
        public int Count;
        public long R;
        public long G;
        public long B;
    }
}
