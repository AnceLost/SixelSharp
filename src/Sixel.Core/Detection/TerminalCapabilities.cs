namespace Sixel.Core.Detection;

/// <summary>Результат определения возможностей терминала.</summary>
public sealed record TerminalCapabilities(
    TerminalKind Kind,
    bool SupportsSixel,
    string Summary,
    string? DetectionSource,
    IReadOnlyList<string> Warnings)
{
    /// <summary>Целевой ли это терминал проекта (WT или VS Code Linux).</summary>
    public bool IsTarget => Kind is TerminalKind.WindowsTerminal or TerminalKind.VsCode;
}
