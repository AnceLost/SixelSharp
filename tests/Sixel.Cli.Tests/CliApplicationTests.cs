using SixLabors.ImageSharp;
using Sixel.Cli.Common;
using Sixel.Core.Detection;
using ImageSharpRgba32 = SixLabors.ImageSharp.PixelFormats.Rgba32;

namespace Sixel.Cli.Tests;

public class CliApplicationTests : IDisposable
{
    private readonly string _tempDirectory;

    public CliApplicationTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "sixel-cli-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
        catch (IOException)
        {
            // best effort
        }
    }

    private static TerminalEnvironment Env(bool isLinux, params (string Key, string Value)[] variables)
        => new(variables.ToDictionary(pair => pair.Key, pair => (string?)pair.Value), isLinux: isLinux);

    private static (int Code, byte[] StandardOutput, string Diagnostics) Run(
        CliProfile profile,
        TerminalEnvironment environment,
        params string[] args)
    {
        using var output = new MemoryStream();
        using var diagnostics = new StringWriter();
        var application = new CliApplication(profile, output, diagnostics, environment);
        var code = application.Run(args);
        return (code, output.ToArray(), diagnostics.ToString());
    }

    private static readonly byte[] SixelHeader = [0x1B, 0x50, 0x71];
    private static readonly byte[] SixelTerminator = [0x1B, 0x5C];

    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "samples", name);

    [Fact]
    public void Detect_VsCode_ReturnsZero()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "detect");

        Assert.Equal(ExitCode.Success, result.Code);
        var text = System.Text.Encoding.UTF8.GetString(result.StandardOutput);
        Assert.Contains("Поддержка Sixel: да", text);
        Assert.Contains("enableImages", text);
    }

    [Fact]
    public void Detect_Kitty_ReturnsTwo()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(false, ("KITTY_WINDOW_ID", "1")),
            "detect");

        Assert.Equal(ExitCode.UnsupportedTerminal, result.Code);
        var text = System.Text.Encoding.UTF8.GetString(result.StandardOutput);
        Assert.Contains("Поддержка Sixel: нет", text);
    }

    [Fact]
    public void RenderToFile_WorksEvenInUnsupportedTerminal()
    {
        var outputPath = Path.Combine(_tempDirectory, "out.six");

        var result = Run(
            CliProfile.VsCodeLinux,
            Env(false, ("KITTY_WINDOW_ID", "1")),
            "render", Sample("two-colors.png"), "-o", outputPath);

        Assert.Equal(ExitCode.Success, result.Code);
        Assert.Empty(result.StandardOutput);
        var bytes = File.ReadAllBytes(outputPath);
        Assert.True(bytes.AsSpan().StartsWith(SixelHeader));
        Assert.True(bytes.AsSpan().EndsWith(SixelTerminator));
    }

    [Fact]
    public void RenderToStdout_UnsupportedTerminal_ReturnsTwoAndWritesNothing()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(false, ("KITTY_WINDOW_ID", "1")),
            "render", Sample("two-colors.png"));

        Assert.Equal(ExitCode.UnsupportedTerminal, result.Code);
        Assert.Empty(result.StandardOutput);
        Assert.Contains("не поддерживает Sixel", result.Diagnostics);
    }

    [Fact]
    public void RenderToStdout_WithForce_IgnoresDetection()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(false, ("KITTY_WINDOW_ID", "1")),
            "render", Sample("two-colors.png"), "--force");

        Assert.Equal(ExitCode.Success, result.Code);
        Assert.True(result.StandardOutput.AsSpan().StartsWith(SixelHeader));
        Assert.True(result.StandardOutput.AsSpan().EndsWith(SixelTerminator));
    }

    [Fact]
    public void RenderToStdout_SupportedTerminal_ReturnsSixelOnly()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "render", Sample("two-colors.png"));

        Assert.Equal(ExitCode.Success, result.Code);
        Assert.True(result.StandardOutput.AsSpan().StartsWith(SixelHeader));
        Assert.True(result.StandardOutput.AsSpan().EndsWith(SixelTerminator));
        Assert.NotEqual((byte)'\n', result.StandardOutput[^1]);
    }

    [Fact]
    public void Info_PrintsDimensionsAndColorCount()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "info", Sample("two-colors.png"));

        Assert.Equal(ExitCode.Success, result.Code);
        var text = System.Text.Encoding.UTF8.GetString(result.StandardOutput);
        Assert.Contains("Формат: PNG", text);
        Assert.Contains("Исходный размер: 8x6", text);
        Assert.Contains("Цветов после квантования: 2", text);
    }

    [Fact]
    public void Info_AppliesDefaultDownscale()
    {
        var path = Path.Combine(_tempDirectory, "wide.png");
        SavePng(path, 900, 10);

        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "info", path);

        Assert.Equal(ExitCode.Success, result.Code);
        var text = System.Text.Encoding.UTF8.GetString(result.StandardOutput);
        Assert.Contains("Размер вывода: 800x9 (уменьшено)", text);
    }

    [Fact]
    public void Strict_TooLargeImage_ReturnsFour()
    {
        var path = Path.Combine(_tempDirectory, "wide.png");
        SavePng(path, 900, 10);

        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "render", path, "--no-downscale", "--strict", "--force");

        Assert.Equal(ExitCode.TooLarge, result.Code);
        Assert.Empty(result.StandardOutput);
        Assert.Contains("больше рекомендуемого", result.Diagnostics);
    }

    [Fact]
    public void InvalidImage_ReturnsThree()
    {
        var path = Path.Combine(_tempDirectory, "broken.png");
        File.WriteAllText(path, "this is not a png");

        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "render", path, "--force");

        Assert.Equal(ExitCode.InvalidImage, result.Code);
        Assert.Contains("некорректное изображение", result.Diagnostics);
    }

    [Fact]
    public void MissingFile_ReturnsOne()
    {
        var result = Run(
            CliProfile.VsCodeLinux,
            Env(true, ("TERM_PROGRAM", "vscode")),
            "render", Path.Combine(_tempDirectory, "missing.png"), "--force");

        Assert.Equal(ExitCode.Error, result.Code);
    }

    [Fact]
    public void UnknownOption_PrintsUsageAndReturnsOne()
    {
        var result = Run(CliProfile.VsCodeLinux, Env(false), "render", "x.png", "--turbo");

        Assert.Equal(ExitCode.Error, result.Code);
        Assert.Contains("неизвестная опция", result.Diagnostics);
        Assert.Contains("Использование:", result.Diagnostics);
    }

    [Fact]
    public void Help_WritesUsageToStdout()
    {
        var result = Run(CliProfile.VsCodeLinux, Env(false), "render", "--help");

        Assert.Equal(ExitCode.Success, result.Code);
        var text = System.Text.Encoding.UTF8.GetString(result.StandardOutput);
        Assert.Contains("Использование:", text);
        Assert.Contains("--no-downscale", text);
    }

    [Fact]
    public void WindowTerminalProfile_UsesThousandPixelLimit()
    {
        var path = Path.Combine(_tempDirectory, "wide.png");
        SavePng(path, 1100, 10);

        var result = Run(
            CliProfile.WindowsTerminal,
            Env(false, ("WT_SESSION", "1")),
            "render", path, "--strict");

        Assert.Equal(ExitCode.TooLarge, result.Code);
    }

    private static void SavePng(string path, int width, int height)
    {
        using var image = new Image<ImageSharpRgba32>(width, height, new ImageSharpRgba32(255, 0, 0, 255));
        image.SaveAsPng(path);
    }
}
