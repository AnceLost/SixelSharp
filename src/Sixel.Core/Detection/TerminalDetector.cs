namespace Sixel.Core.Detection;

/// <summary>
/// Определение Sixel-возможностей по переменным окружения. У Sixel нет
/// handshake, поэтому всё, что можно сделать надёжно, — распознать известные
/// маркеры и честно сказать «неизвестно».
/// </summary>
public static class TerminalDetector
{
    public static TerminalCapabilities Detect() => Detect(TerminalEnvironment.Capture());

    public static TerminalCapabilities Detect(TerminalEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);

        var term = environment.Get("TERM");
        var termProgram = environment.Get("TERM_PROGRAM");
        var kittyWindow = environment.Get("KITTY_WINDOW_ID");
        var wtSession = environment.Get("WT_SESSION");

        // VS Code проверяем до Kitty: переменные родительского терминала могут
        // просочиться во вложенную оболочку, а TERM_PROGRAM=vscode — явный маркер.
        if (termProgram is not null && termProgram.Equals("vscode", StringComparison.OrdinalIgnoreCase))
        {
            return DetectVsCode(environment, wtSession is not null);
        }

        if (kittyWindow is not null ||
            (term?.Contains("kitty", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return new TerminalCapabilities(
                TerminalKind.Kitty,
                SupportsSixel: false,
                "Kitty: используется Kitty Graphics Protocol, Sixel не поддерживается.",
                kittyWindow is not null ? "KITTY_WINDOW_ID" : "TERM",
                ["Kitty не является целевым терминалом. Не путайте Sixel с ESC _ G."]);
        }

        if (wtSession is not null)
        {
            return new TerminalCapabilities(
                TerminalKind.WindowsTerminal,
                SupportsSixel: true,
                "Windows Terminal (Sixel с версии 1.22).",
                "WT_SESSION",
                []);
        }

        if (termProgram is not null && termProgram.Equals("WezTerm", StringComparison.OrdinalIgnoreCase))
        {
            return new TerminalCapabilities(
                TerminalKind.WezTerm,
                SupportsSixel: true,
                "WezTerm: Sixel поддерживается.",
                "TERM_PROGRAM",
                ["WezTerm не является целевым терминалом; вывод не гарантируется."]);
        }

        if (termProgram is not null && termProgram.Equals("iTerm.app", StringComparison.OrdinalIgnoreCase))
        {
            return new TerminalCapabilities(
                TerminalKind.Iterm2,
                SupportsSixel: true,
                "iTerm2: Sixel поддерживается.",
                "TERM_PROGRAM",
                ["iTerm2 не является целевым терминалом; вывод не гарантируется."]);
        }

        if (term?.Contains("sixel", StringComparison.OrdinalIgnoreCase) ?? false)
        {
            return new TerminalCapabilities(
                TerminalKind.Unknown,
                SupportsSixel: true,
                "TERM сообщает о поддержке Sixel.",
                "TERM",
                ["Терминал не распознан; используется эвристика по TERM."]);
        }

        return new TerminalCapabilities(
            TerminalKind.Unknown,
            SupportsSixel: false,
            "Не удалось определить поддержку Sixel по переменным окружения.",
            termProgram is not null ? "TERM_PROGRAM" : "TERM",
            [
                "Целевые терминалы: Windows Terminal 1.22+ и VS Code (Linux) с включённым enableImages.",
                "Если терминал поддерживает Sixel, используйте --force или -o для записи в файл.",
            ]);
    }

    private static TerminalCapabilities DetectVsCode(TerminalEnvironment environment, bool insideWindowsTerminal)
    {
        var warnings = new List<string>
        {
            "VS Code: требуется \"terminal.integrated.enableImages\": true.",
            "VS Code: требуется \"terminal.integrated.gpuAcceleration\": \"auto\" или \"on\".",
        };

        if (environment.IsWindows)
        {
            warnings.Add(
                "VS Code на Windows: Sixel может не пройти через ConPTY; поддержка не гарантируется.");
        }

        if (environment.IsMacOS)
        {
            warnings.Add("VS Code на macOS не является целевой средой.");
        }

        if (insideWindowsTerminal)
        {
            warnings.Add(
                "WT_SESSION виден из VS Code: вложенный ConPTY может испортить Sixel-поток.");
        }

        var summary = environment.IsLinux
            ? "Visual Studio Code (Linux), xterm.js + image addon."
            : "Visual Studio Code.";

        return new TerminalCapabilities(
            TerminalKind.VsCode,
            SupportsSixel: true,
            summary,
            "TERM_PROGRAM",
            warnings);
    }
}
