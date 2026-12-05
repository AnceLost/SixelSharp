using Sixel.Cli.Common;

namespace Sixel.Cli.Tests;

public class CommandParserTests
{
    [Fact]
    public void Render_WithAllOptions_IsParsed()
    {
        var result = CommandParser.Parse([
            "render", "image.png",
            "-o", "out.six",
            "--width", "800",
            "--height", "600",
            "--colors", "16",
            "--no-dither",
            "--no-downscale",
            "--strict",
            "--force",
        ]);

        Assert.True(result.IsSuccess);
        var options = result.Options;
        Assert.Equal(CliCommand.Render, options.Command);
        Assert.Equal("image.png", options.ImagePath);
        Assert.Equal("out.six", options.OutputPath);
        Assert.Equal(800, options.Width);
        Assert.Equal(600, options.Height);
        Assert.Equal(16, options.Colors);
        Assert.False(options.Dither);
        Assert.False(options.Downscale);
        Assert.True(options.Strict);
        Assert.True(options.Force);
    }

    [Fact]
    public void EqualsSyntax_IsSupported()
    {
        var result = CommandParser.Parse(["render", "image.png", "--width=320", "--output=out.six"]);

        Assert.True(result.IsSuccess);
        Assert.Equal(320, result.Options.Width);
        Assert.Equal("out.six", result.Options.OutputPath);
    }

    [Fact]
    public void Defaults_AreCorrect()
    {
        var result = CommandParser.Parse(["render", "image.png"]);

        Assert.True(result.IsSuccess);
        Assert.Equal(256, result.Options.Colors);
        Assert.True(result.Options.Dither);
        Assert.True(result.Options.Downscale);
        Assert.False(result.Options.Strict);
        Assert.False(result.Options.Force);
        Assert.Null(result.Options.OutputPath);
    }

    [Theory]
    [InlineData("detect")]
    [InlineData("info")]
    [InlineData("render")]
    public void Help_IsRecognizedAsFirstToken(string command)
    {
        var result = CommandParser.Parse([command, "--help"]);

        Assert.True(result.IsSuccess);
        Assert.True(result.Options.Help);
    }

    [Fact]
    public void Version_IsRecognized()
    {
        var result = CommandParser.Parse(["render", "image.png", "--version"]);

        Assert.True(result.IsSuccess);
        Assert.True(result.Options.Version);
    }

    [Fact]
    public void MissingCommand_IsError()
    {
        var result = CommandParser.Parse([]);

        Assert.False(result.IsSuccess);
        Assert.Contains("не указана команда", result.Error);
    }

    [Fact]
    public void UnknownCommand_IsError()
    {
        var result = CommandParser.Parse(["paint", "x.png"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("неизвестная команда", result.Error);
    }

    [Fact]
    public void UnknownOption_IsError()
    {
        var result = CommandParser.Parse(["render", "x.png", "--turbo"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("неизвестная опция", result.Error);
    }

    [Fact]
    public void MissingOptionValue_IsError()
    {
        var result = CommandParser.Parse(["render", "x.png", "--width"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("требует значение", result.Error);
    }

    [Fact]
    public void InvalidNumber_IsError()
    {
        var result = CommandParser.Parse(["render", "x.png", "--colors", "many"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("не является целым числом", result.Error);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("257")]
    [InlineData("-1")]
    public void ColorsOutOfRange_IsError(string value)
    {
        var result = CommandParser.Parse(["render", "x.png", "--colors", value]);

        Assert.False(result.IsSuccess);
        Assert.Contains("1..256", result.Error);
    }

    [Fact]
    public void RenderWithoutImage_IsError()
    {
        var result = CommandParser.Parse(["render", "-o", "out.six"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("требует путь", result.Error);
    }

    [Fact]
    public void InfoWithoutImage_IsError()
    {
        var result = CommandParser.Parse(["info"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("требует путь", result.Error);
    }

    [Fact]
    public void DetectWithImage_IsError()
    {
        var result = CommandParser.Parse(["detect", "x.png"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("не принимает изображение", result.Error);
    }

    [Fact]
    public void DetectWithRenderOptions_IsError()
    {
        var result = CommandParser.Parse(["detect", "--force"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("не применимы", result.Error);
    }

    [Fact]
    public void DoubleDash_AllowsDashPrefixedPath()
    {
        var result = CommandParser.Parse(["render", "--", "-image.png"]);

        Assert.True(result.IsSuccess);
        Assert.Equal("-image.png", result.Options.ImagePath);
    }

    [Fact]
    public void TwoPositionals_AreError()
    {
        var result = CommandParser.Parse(["render", "a.png", "b.png"]);

        Assert.False(result.IsSuccess);
        Assert.Contains("лишний аргумент", result.Error);
    }
}
