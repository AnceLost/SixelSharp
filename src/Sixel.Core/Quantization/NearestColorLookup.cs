using Sixel.Core.Rendering;

namespace Sixel.Core.Quantization;

/// <summary>
/// Поиск ближайшего цвета палитры с кэшем по 5-битной сетке RGB. Кэш превращает
/// поиск в O(1) после первого обращения к оттенку, что важно для дизеринга.
/// </summary>
internal sealed class NearestColorLookup
{
    private readonly Palette _palette;
    private readonly short[] _cache = new short[32 * 32 * 32];

    public NearestColorLookup(Palette palette)
    {
        _palette = palette;
        Array.Fill(_cache, (short)-1);
    }

    public byte Find(int r, int g, int b)
    {
        var key = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
        var cached = _cache[key];
        if (cached >= 0)
        {
            return (byte)cached;
        }

        // Ищем по центру 5-битной корзины: результат не зависит от того, какой
        // именно пиксель первым попал в корзину.
        var centerR = ((key >> 10) << 3) + 4;
        var centerG = (((key >> 5) & 31) << 3) + 4;
        var centerB = ((key & 31) << 3) + 4;

        var bestIndex = 0;
        var bestDistance = int.MaxValue;
        for (var i = 0; i < _palette.Count; i++)
        {
            var color = _palette[i];
            var dr = centerR - color.R;
            var dg = centerG - color.G;
            var db = centerB - color.B;
            var distance = (dr * dr) + (dg * dg) + (db * db);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        _cache[key] = (short)bestIndex;
        return (byte)bestIndex;
    }
}
