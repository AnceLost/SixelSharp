using Sixel.Core.Rendering;

namespace Sixel.Core.Quantization;

/// <summary>
/// Median cut: рекурсивно делит набор цветов по каналу с наибольшим разбросом,
/// пока не получится нужное количество палитровых цветов.
/// </summary>
internal static class MedianCut
{
    private static readonly IComparer<ColorPoint> RedComparer =
        Comparer<ColorPoint>.Create(static (a, b) => CompareChannel(a, b, 0));

    private static readonly IComparer<ColorPoint> GreenComparer =
        Comparer<ColorPoint>.Create(static (a, b) => CompareChannel(a, b, 1));

    private static readonly IComparer<ColorPoint> BlueComparer =
        Comparer<ColorPoint>.Create(static (a, b) => CompareChannel(a, b, 2));

    public static Palette BuildPalette(ColorPoint[] points, int maxColors)
    {
        if (points.Length == 0)
        {
            // Изображение не может быть пустым, но защищаемся от 0-пиксельного входа.
            return new Palette([new RgbColor(0, 0, 0)]);
        }

        var boxes = new List<Box>(Math.Min(maxColors, points.Length))
        {
            Box.Create(points, 0, points.Length),
        };

        while (boxes.Count < maxColors)
        {
            var bestIndex = -1;
            long bestScore = 0;
            for (var i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i];
                if (box.Length < 2 || box.Range == 0)
                {
                    continue;
                }

                var score = (long)box.Population * box.Range;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
            {
                break;
            }

            var target = boxes[bestIndex];
            var compare = target.Channel switch
            {
                0 => RedComparer,
                1 => GreenComparer,
                _ => BlueComparer,
            };

            Array.Sort(points, target.Start, target.Length, compare);

            var split = FindWeightedMedian(points, target);
            boxes.RemoveAt(bestIndex);
            boxes.Add(Box.Create(points, target.Start, split - target.Start));
            boxes.Add(Box.Create(points, split, target.End - split));
        }

        var colors = new RgbColor[boxes.Count];
        for (var i = 0; i < boxes.Count; i++)
        {
            colors[i] = Average(points, boxes[i]);
        }

        return new Palette(colors);
    }

    private static RgbColor Average(ColorPoint[] points, Box box)
    {
        long r = 0;
        long g = 0;
        long b = 0;
        long count = 0;
        for (var i = box.Start; i < box.End; i++)
        {
            var point = points[i];
            r += (long)point.R * point.Count;
            g += (long)point.G * point.Count;
            b += (long)point.B * point.Count;
            count += point.Count;
        }

        if (count == 0)
        {
            return new RgbColor(0, 0, 0);
        }

        return new RgbColor(
            (byte)((r + (count / 2)) / count),
            (byte)((g + (count / 2)) / count),
            (byte)((b + (count / 2)) / count));
    }

    private static int FindWeightedMedian(ColorPoint[] points, Box box)
    {
        long half = box.Population / 2;
        long cumulative = 0;
        // По умолчанию доминирующий последний цвет отделяется в правую часть.
        var split = box.End - 1;

        for (var i = box.Start; i < box.End - 1; i++)
        {
            cumulative += points[i].Count;
            if (cumulative >= half)
            {
                split = i + 1;
                break;
            }
        }

        // Обе части обязаны быть непустыми.
        if (split <= box.Start)
        {
            split = box.Start + 1;
        }

        if (split >= box.End)
        {
            split = box.End - 1;
        }

        return split;
    }

    private static int CompareChannel(ColorPoint a, ColorPoint b, int channel)
    {
        var primary = channel switch
        {
            0 => a.R.CompareTo(b.R),
            1 => a.G.CompareTo(b.G),
            _ => a.B.CompareTo(b.B),
        };

        if (primary != 0)
        {
            return primary;
        }

        // Полностью детерминированный порядок при равных каналах.
        var secondary = a.R.CompareTo(b.R);
        if (secondary != 0)
        {
            return secondary;
        }

        secondary = a.G.CompareTo(b.G);
        if (secondary != 0)
        {
            return secondary;
        }

        secondary = a.B.CompareTo(b.B);
        if (secondary != 0)
        {
            return secondary;
        }

        return a.Count.CompareTo(b.Count);
    }

    private readonly record struct Box(int Start, int Length, long Population, int Range, int Channel)
    {
        public int End => Start + Length;

        public static Box Create(ColorPoint[] points, int start, int length)
        {
            byte minR = 255, minG = 255, minB = 255;
            byte maxR = 0, maxG = 0, maxB = 0;
            long population = 0;

            for (var i = start; i < start + length; i++)
            {
                var point = points[i];
                if (point.R < minR) minR = point.R;
                if (point.G < minG) minG = point.G;
                if (point.B < minB) minB = point.B;
                if (point.R > maxR) maxR = point.R;
                if (point.G > maxG) maxG = point.G;
                if (point.B > maxB) maxB = point.B;
                population += point.Count;
            }

            var rangeR = maxR - minR;
            var rangeG = maxG - minG;
            var rangeB = maxB - minB;

            var channel = 0;
            var range = rangeR;
            if (rangeG > range)
            {
                channel = 1;
                range = rangeG;
            }

            if (rangeB > range)
            {
                channel = 2;
                range = rangeB;
            }

            return new Box(start, length, population, range, channel);
        }
    }
}
