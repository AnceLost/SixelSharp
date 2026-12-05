namespace Sixel.Cli.Common;

public enum CliCommand
{
    None,
    Detect,
    Info,
    Render,
}

/// <summary>Разобранные аргументы командной строки.</summary>
public sealed record CliOptions
{
    public CliCommand Command { get; init; }

    public string? ImagePath { get; init; }

    public string? OutputPath { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public int Colors { get; init; } = 256;

    public bool Dither { get; init; } = true;

    public bool Downscale { get; init; } = true;

    public bool Strict { get; init; }

    public bool Force { get; init; }

    public bool Help { get; init; }

    public bool Version { get; init; }
}

public sealed record ParseResult(CliOptions Options, string? Error)
{
    public bool IsSuccess => Error is null;
}
