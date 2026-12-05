namespace Sixel.Cli.Common;

public readonly record struct ImageSize(int Width, int Height);

/// <summary>Вписывание изображения в ограничивающий прямоугольник с сохранением пропорций.</summary>
public static class ImageSizer
{
    public static ImageSize Fit(int width, int height, int? maxWidth, int? maxHeight)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Размеры изображения должны быть положительными.");
        }

        if (maxWidth is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxWidth), maxWidth, "Ограничение ширины должно быть положительным.");
        }

        if (maxHeight is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxHeight), maxHeight, "Ограничение высоты должно быть положительным.");
        }

        if (!maxWidth.HasValue && !maxHeight.HasValue)
        {
            return new ImageSize(width, height);
        }

        var scale = 1.0;
        if (maxWidth.HasValue)
        {
            scale = Math.Min(scale, maxWidth.Value / (double)width);
        }

        if (maxHeight.HasValue)
        {
            scale = Math.Min(scale, maxHeight.Value / (double)height);
        }

        // Не увеличиваем маленькие картинки: --width/--height — это максимум.
        if (scale >= 1.0)
        {
            return new ImageSize(width, height);
        }

        var targetWidth = Math.Max(1, (int)Math.Round(width * scale, MidpointRounding.AwayFromZero));
        var targetHeight = Math.Max(1, (int)Math.Round(height * scale, MidpointRounding.AwayFromZero));
        return new ImageSize(targetWidth, targetHeight);
    }
}
