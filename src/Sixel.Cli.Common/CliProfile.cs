using Sixel.Core.Detection;

namespace Sixel.Cli.Common;

/// <summary>
/// Различия между двумя целевыми CLI. Вся остальная логика общая.
/// </summary>
public sealed record CliProfile(
    string ExecutableName,
    string DisplayName,
    TerminalKind TargetKind,
    int MaxWidth,
    int MaxHeight,
    bool DownscaleByDefault,
    bool PrintVsCodeHints)
{
    /// <summary>Windows Terminal: практический предел ~1000x1000, downscale не форсируем.</summary>
    public static CliProfile WindowsTerminal => new(
        "sixel-wt",
        "Windows Terminal 1.22+",
        TerminalKind.WindowsTerminal,
        MaxWidth: 1000,
        MaxHeight: 1000,
        DownscaleByDefault: false,
        PrintVsCodeHints: false);

    /// <summary>VS Code Linux: xterm.js плохо переносит большие картинки, downscale до 800x800.</summary>
    public static CliProfile VsCodeLinux => new(
        "sixel-vscode",
        "VS Code (Linux)",
        TerminalKind.VsCode,
        MaxWidth: 800,
        MaxHeight: 800,
        DownscaleByDefault: true,
        PrintVsCodeHints: true);
}
