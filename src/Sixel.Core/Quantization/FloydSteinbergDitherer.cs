using Sixel.Core.Rendering;

namespace Sixel.Core.Quantization;

/// <summary>
/// Классический Floyd–Steinberg: ошибка квантования распределяется на соседние
/// пиксели вправо, вниз-влево, вниз и вниз-вправо с весами 7/16, 3/16, 5/16, 1/16.
/// </summary>
internal static class FloydSteinbergDitherer
{
    public static byte[] Map(RgbaImage image, Palette palette, NearestColorLookup lookup)
    {
        var width = image.Width;
        var height = image.Height;
        var pixels = image.Pixels.Span;
        var indices = new byte[width * height];

        // Ошибки хранятся с множителем 16, чтобы работать в целых числах.
        // Два дополнительных пикселя по краям — буфер для ошибок, вылетающих
        // за границу строки.
        var stride = (width + 2) * 3;
        var current = new int[stride];
        var next = new int[stride];

        for (var y = 0; y < height; y++)
        {
            Array.Clear(next);
            var rowStart = y * width;

            for (var x = 0; x < width; x++)
            {
                var baseColor = pixels[rowStart + x].CompositeOnBlack();
                var offset = (x + 1) * 3;

                var r = Clamp(baseColor.R + DivideBy16(current[offset]));
                var g = Clamp(baseColor.G + DivideBy16(current[offset + 1]));
                var b = Clamp(baseColor.B + DivideBy16(current[offset + 2]));

                var index = lookup.Find(r, g, b);
                indices[rowStart + x] = index;
                var chosen = palette[index];

                var errorR = r - chosen.R;
                var errorG = g - chosen.G;
                var errorB = b - chosen.B;

                // Вправо (7/16) — та же строка.
                current[offset + 3] += errorR * 7;
                current[offset + 4] += errorG * 7;
                current[offset + 5] += errorB * 7;

                // Вниз-влево (3/16).
                next[offset - 3] += errorR * 3;
                next[offset - 2] += errorG * 3;
                next[offset - 1] += errorB * 3;

                // Вниз (5/16).
                next[offset] += errorR * 5;
                next[offset + 1] += errorG * 5;
                next[offset + 2] += errorB * 5;

                // Вниз-вправо (1/16).
                next[offset + 3] += errorR;
                next[offset + 4] += errorG;
                next[offset + 5] += errorB;
            }

            (current, next) = (next, current);
        }

        return indices;
    }

    private static int Clamp(int value) => value switch
    {
        < 0 => 0,
        > 255 => 255,
        _ => value,
    };

    private static int DivideBy16(int value)
    {
        if (value >= 0)
        {
            return (value + 8) >> 4;
        }

        return -((-value + 8) >> 4);
    }
}
