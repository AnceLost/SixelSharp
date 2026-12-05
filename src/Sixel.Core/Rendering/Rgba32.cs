using System.Runtime.InteropServices;

namespace Sixel.Core.Rendering;

/// <summary>
/// Пиксель RGBA. Структура намеренно не зависит от ImageSharp: Core работает
/// только с сырыми пикселями и про Sixel-формат.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly struct Rgba32 : IEquatable<Rgba32>
{
    public Rgba32(byte r, byte g, byte b, byte a = 255)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public byte R { get; }

    public byte G { get; }

    public byte B { get; }

    public byte A { get; }

    /// <summary>Накладывает пиксель на чёрный фон (Sixel не умеет в прозрачность).</summary>
    public RgbColor CompositeOnBlack()
    {
        if (A == 255)
        {
            return new RgbColor(R, G, B);
        }

        return new RgbColor(
            (byte)((R * A + 127) / 255),
            (byte)((G * A + 127) / 255),
            (byte)((B * A + 127) / 255));
    }

    public bool Equals(Rgba32 other) => R == other.R && G == other.G && B == other.B && A == other.A;

    public override bool Equals(object? obj) => obj is Rgba32 other && Equals(other);

    public override int GetHashCode() => (R << 24) | (G << 16) | (B << 8) | A;

    public override string ToString() => $"rgba({R},{G},{B},{A})";

    public static bool operator ==(Rgba32 left, Rgba32 right) => left.Equals(right);

    public static bool operator !=(Rgba32 left, Rgba32 right) => !left.Equals(right);
}
