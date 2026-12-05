namespace Sixel.Core.Quantization;

/// <summary>
/// Цвет-точка гистограммы вместе с количеством пикселей, которые в неё попали.
/// </summary>
internal readonly record struct ColorPoint(byte R, byte G, byte B, int Count);
