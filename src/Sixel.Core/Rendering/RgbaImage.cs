namespace Sixel.Core.Rendering;

/// <summary>
/// Неизменяемое растровое изображение в RGBA. Пиксели хранятся построчно,
/// слева направо и сверху вниз.
/// </summary>
public sealed class RgbaImage
{
    private readonly Rgba32[] _pixels;

    public RgbaImage(int width, int height, ReadOnlySpan<Rgba32> pixels)
    {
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

        if (pixels.Length != width * height)
        {
            throw new ArgumentException(
                $"Ожидалось {width * height} пикселей, получено {pixels.Length}.",
                nameof(pixels));
        }

        Width = width;
        Height = height;
        _pixels = pixels.ToArray();
    }

    public int Width { get; }

    public int Height { get; }

    public ReadOnlyMemory<Rgba32> Pixels => _pixels;

    public Rgba32 this[int x, int y] => _pixels[(y * Width) + x];

    /// <summary>
    /// Создаёт изображение из плотного буфера R,G,B,A (по 4 байта на пиксель).
    /// </summary>
    public static RgbaImage FromRgbaBytes(int width, int height, ReadOnlySpan<byte> rgba)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Размеры изображения должны быть положительными.");
        }

        var expected = checked(width * height * 4);
        if (rgba.Length != expected)
        {
            throw new ArgumentException(
                $"Ожидалось {expected} байт RGBA, получено {rgba.Length}.",
                nameof(rgba));
        }

        var pixels = new Rgba32[width * height];
        for (var i = 0; i < pixels.Length; i++)
        {
            var offset = i * 4;
            pixels[i] = new Rgba32(rgba[offset], rgba[offset + 1], rgba[offset + 2], rgba[offset + 3]);
        }

        return new RgbaImage(width, height, pixels);
    }
}
