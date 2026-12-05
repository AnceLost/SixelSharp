namespace Sixel.Cli.Common;

/// <summary>Exit codes, общие для обоих CLI (зафиксированы в спецификации).</summary>
public static class ExitCode
{
    public const int Success = 0;
    public const int Error = 1;
    public const int UnsupportedTerminal = 2;
    public const int InvalidImage = 3;
    public const int TooLarge = 4;
}
