namespace Sixel.Core.Quantization;

/// <summary>
/// Настройки квантования.
/// </summary>
public sealed record QuantizationOptions
{
    /// <summary>Максимальное количество цветов в палитре (1..256).</summary>
    public int MaxColors { get; init; } = Rendering.Palette.MaxColors;

    /// <summary>Включить дизеринг Floyd–Steinberg (по умолчанию включён).</summary>
    public bool Dither { get; init; } = true;

    internal void Validate()
    {
        if (MaxColors is < 1 or > Rendering.Palette.MaxColors)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxColors),
                MaxColors,
                $"Количество цветов должно быть в диапазоне 1..{Rendering.Palette.MaxColors}.");
        }
    }
}
