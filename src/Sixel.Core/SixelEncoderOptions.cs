using Sixel.Core.Quantization;

namespace Sixel.Core;

/// <summary>
/// Настройки энкодера.
/// </summary>
public sealed record SixelEncoderOptions
{
    /// <summary>Максимальное число цветов палитры (1..256).</summary>
    public int MaxColors { get; init; } = Rendering.Palette.MaxColors;

    /// <summary>Дизеринг Floyd–Steinberg. По умолчанию включён.</summary>
    public bool Dither { get; init; } = true;

    /// <summary>Писать ли raster attributes (<c>"1;1;W;H</c>). По умолчанию да.</summary>
    public bool WriteRasterAttributes { get; init; } = true;

    internal QuantizationOptions ToQuantizationOptions() => new()
    {
        MaxColors = MaxColors,
        Dither = Dither,
    };
}
