using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using Sixel.Core.Rendering;
using ImageSharpImage = SixLabors.ImageSharp.Image;
using ImageSharpRgba32 = SixLabors.ImageSharp.PixelFormats.Rgba32;

namespace Sixel.Cli.Common;

/// <summary>
/// Абстаркция над <see cref="RgbaImage"/>, добавляющая несколько полей 
/// </summary>
/// <param name="Image">Сам <see cref="RgbaImage"/></param>
public sealed record LoadedImage(
    RgbaImage Image,
    string FormatName,
    int OriginalWidth,
    int OriginalHeight,
    bool WasResized);

/// <summary>
/// Загрузка PNG/JPEG через ImageSharp. Core не зависит от ImageSharp: здесь
/// пиксели конвертируются в <see cref="RgbaImage"/>.
/// </summary>
public static class ImageLoader
{
    public static LoadedImage Load(string path, int? maxWidth, int? maxHeight)
    {
        // Изображение чужого формата
        using var image = ImageSharpImage.Load<ImageSharpRgba32>(path);

        // Подстраиваем размер
        var originalWidth = image.Width;
        var originalHeight = image.Height;
        var target = ImageSizer.Fit(originalWidth, originalHeight, maxWidth, maxHeight);
        var resized = target.Width != originalWidth || target.Height != originalHeight;

        if (resized)
        {
            image.Mutate(context => context.Resize(new ResizeOptions
            {
                Size = new Size(target.Width, target.Height),
                Mode = ResizeMode.Stretch,
                Sampler = KnownResamplers.Lanczos3,
                Compand = true,
            }));
        }

        // Самая главная математика - запись изображения в массив байт уже НАШЕГО формата
        var pixels = new Rgba32[image.Width * image.Height];
        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                var offset = y * image.Width;
                for (var x = 0; x < row.Length; x++)
                {
                    var pixel = row[x];
                    pixels[offset + x] = new Rgba32(pixel.R, pixel.G, pixel.B, pixel.A);
                }
            }
        });

        var format = image.Metadata.DecodedImageFormat?.Name ?? "unknown";

        // Создаем объект изображения НАШЕГО формата
        var rgba = new RgbaImage(image.Width, image.Height, pixels);
        return new LoadedImage(rgba, format, originalWidth, originalHeight, resized);
    }
}
