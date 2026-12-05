using Sixel.Core.Detection;

namespace Sixel.Core.Tests;

public class DetectionTests
{
    private static TerminalEnvironment Env(
        bool isWindows,
        bool isLinux,
        bool isMacOS,
        params (string Key, string Value)[] variables)
    {
        var dictionary = variables.ToDictionary(pair => pair.Key, pair => (string?)pair.Value);
        return new TerminalEnvironment(dictionary, isWindows, isMacOS, isLinux);
    }

    [Fact]
    public void WindowsTerminal_IsDetectedByWtSession()
    {
        var result = TerminalDetector.Detect(Env(true, false, false, ("WT_SESSION", "abc")));

        Assert.Equal(TerminalKind.WindowsTerminal, result.Kind);
        Assert.True(result.SupportsSixel);
        Assert.Equal("WT_SESSION", result.DetectionSource);
    }

    [Fact]
    public void VsCodeLinux_IsSupported_AndPrintsSettingsHints()
    {
        var result = TerminalDetector.Detect(Env(false, true, false, ("TERM_PROGRAM", "vscode")));

        Assert.Equal(TerminalKind.VsCode, result.Kind);
        Assert.True(result.SupportsSixel);
        Assert.Contains(result.Warnings, warning => warning.Contains("enableImages"));
        Assert.Contains(result.Warnings, warning => warning.Contains("gpuAcceleration"));
    }

    [Fact]
    public void VsCodeOnWindows_IsSupportedWithConptyWarning()
    {
        var result = TerminalDetector.Detect(Env(true, false, false, ("TERM_PROGRAM", "vscode")));

        Assert.True(result.SupportsSixel);
        Assert.Contains(result.Warnings, warning => warning.Contains("ConPTY"));
    }

    [Fact]
    public void VsCodeWinsOverInheritedWtSession()
    {
        var result = TerminalDetector.Detect(Env(
            true, false, false,
            ("TERM_PROGRAM", "vscode"),
            ("WT_SESSION", "abc")));

        Assert.Equal(TerminalKind.VsCode, result.Kind);
        Assert.Contains(result.Warnings, warning => warning.Contains("вложенный ConPTY"));
    }

    [Fact]
    public void Kitty_IsNotSupported()
    {
        var result = TerminalDetector.Detect(Env(false, false, false, ("KITTY_WINDOW_ID", "1")));

        Assert.Equal(TerminalKind.Kitty, result.Kind);
        Assert.False(result.SupportsSixel);
    }

    [Fact]
    public void KittyTerm_IsNotSupported()
    {
        var result = TerminalDetector.Detect(Env(false, false, false, ("TERM", "xterm-kitty")));

        Assert.Equal(TerminalKind.Kitty, result.Kind);
        Assert.False(result.SupportsSixel);
    }

    [Fact]
    public void WezTerm_IsSupportedButNotTarget()
    {
        var result = TerminalDetector.Detect(Env(false, false, false, ("TERM_PROGRAM", "WezTerm")));

        Assert.Equal(TerminalKind.WezTerm, result.Kind);
        Assert.True(result.SupportsSixel);
        Assert.False(result.IsTarget);
    }

    [Fact]
    public void Iterm2_IsSupportedButNotTarget()
    {
        var result = TerminalDetector.Detect(Env(false, false, true, ("TERM_PROGRAM", "iTerm.app")));

        Assert.Equal(TerminalKind.Iterm2, result.Kind);
        Assert.True(result.SupportsSixel);
        Assert.False(result.IsTarget);
    }

    [Fact]
    public void UnknownTerm_DoesNotSupportSixel()
    {
        var result = TerminalDetector.Detect(Env(false, true, false, ("TERM", "xterm-256color")));

        Assert.Equal(TerminalKind.Unknown, result.Kind);
        Assert.False(result.SupportsSixel);
    }

    [Fact]
    public void TermSixelMarker_IsTrusted()
    {
        var result = TerminalDetector.Detect(Env(false, false, false, ("TERM", "xterm-sixel")));

        Assert.True(result.SupportsSixel);
    }

    [Fact]
    public void EmptyValues_AreIgnored()
    {
        var result = TerminalDetector.Detect(Env(false, false, false, ("WT_SESSION", " "), ("TERM_PROGRAM", "")));

        Assert.False(result.SupportsSixel);
    }
}
