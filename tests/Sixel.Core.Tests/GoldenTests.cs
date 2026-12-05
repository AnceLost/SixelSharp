using Sixel.Core;

namespace Sixel.Core.Tests;

public class GoldenTests
{
    public static IEnumerable<object[]> GoldenCases()
    {
        var directory = Path.Combine(TestImages.SamplesDirectory, "golden");
        foreach (var file in Directory.GetFiles(directory, "*.six").OrderBy(path => path, StringComparer.Ordinal))
        {
            yield return [Path.GetFileNameWithoutExtension(file)];
        }
    }

    [Theory]
    [MemberData(nameof(GoldenCases))]
    public void EncodedSample_MatchesGoldenFile(string name)
    {
        var image = TestImages.Load(TestImages.SamplePath(name + ".png"));
        var encoder = new SixelEncoder(new SixelEncoderOptions
        {
            MaxColors = 256,
            Dither = true,
            WriteRasterAttributes = true,
        });

        var actual = encoder.Encode(image);
        var expected = File.ReadAllBytes(Path.Combine(
            TestImages.SamplesDirectory,
            "golden",
            name + ".six"));

        Assert.Equal(expected.Length, actual.Length);
        Assert.Equal(expected, actual);
    }
}
