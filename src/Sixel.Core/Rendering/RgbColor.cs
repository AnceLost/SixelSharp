using System.Runtime.InteropServices;

namespace Sixel.Core.Rendering;

/// <summary>
/// Цвет в формате RGB (без альфы). Используется палитрой Sixel.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly struct RgbColor : IEquatable<RgbColor>
{
    public RgbColor(byte r, byte g, byte b)
    {
        R = r;
        G = g;
        B = b;
    }

    public byte R { get; }

    public byte G { get; }

    public byte B { get; }

    /// <summary>Переводит компоненту 0..255 в проценты 0..100, как требует Sixel (Pu=2).</summary>
    public static byte ToPercent(byte component) => (byte)((component * 100 + 127) / 255);

    public bool Equals(RgbColor other) => R == other.R && G == other.G && B == other.B;

    public override bool Equals(object? obj) => obj is RgbColor other && Equals(other);

    public override int GetHashCode() => (R << 16) | (G << 8) | B;

    public override string ToString() => $"#{R:X2}{G:X2}{B:X2}";

    public static bool operator ==(RgbColor left, RgbColor right) => left.Equals(right);

    public static bool operator !=(RgbColor left, RgbColor right) => !left.Equals(right);
}
