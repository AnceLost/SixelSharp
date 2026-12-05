using System.Runtime.InteropServices;

namespace Sixel.Core.Detection;

/// <summary>
/// Снимок окружения, по которому определяется терминал. Отдельный тип позволяет
/// тестировать detection без подмены переменных процесса.
/// </summary>
public sealed class TerminalEnvironment
{
    private readonly IReadOnlyDictionary<string, string?> _variables;

    public TerminalEnvironment(
        IReadOnlyDictionary<string, string?> variables,
        bool isWindows = false,
        bool isMacOS = false,
        bool isLinux = false)
    {
        _variables = variables ?? throw new ArgumentNullException(nameof(variables));
        IsWindows = isWindows;
        IsMacOS = isMacOS;
        IsLinux = isLinux;
    }

    public bool IsWindows { get; }

    public bool IsMacOS { get; }

    public bool IsLinux { get; }

    public string? Get(string name)
        => _variables.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    /// <summary>Читает реальное окружение текущего процесса.</summary>
    public static TerminalEnvironment Capture()
    {
        var variables = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string key)
            {
                variables[key] = entry.Value?.ToString();
            }
        }

        return new TerminalEnvironment(
            variables,
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            RuntimeInformation.IsOSPlatform(OSPlatform.OSX),
            RuntimeInformation.IsOSPlatform(OSPlatform.Linux));
    }
}
