using System.Text;
using SixLabors.ImageSharp;
using Sixel.Core;
using Sixel.Core.Detection;
using Sixel.Core.Quantization;

namespace Sixel.Cli.Common;

/// <summary>
/// Общий раннер обоих CLI. Тонкие обёртки задают только <see cref="CliProfile"/>
/// и стандартные потоки ввода-вывода.
/// </summary>
public sealed class CliApplication
{
    private readonly CliProfile _profile;
    private readonly Stream _standardOutput;
    private readonly TextWriter _diagnostics;
    private readonly TerminalEnvironment _environment;

    public CliApplication(
        CliProfile profile,
        Stream standardOutput,
        TextWriter diagnostics,
        TerminalEnvironment? environment = null)
    {
        _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _standardOutput = standardOutput ?? throw new ArgumentNullException(nameof(standardOutput));
        _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
        _environment = environment ?? TerminalEnvironment.Capture();
    }

    /// <summary>
    /// Общая входная функция, где решается, какую команду из <paramref name="args"/> исполнять.
    /// </summary>
    public int Run(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var parsed = CommandParser.Parse(args);
        if (!parsed.IsSuccess)
        {
            _diagnostics.WriteLine($"{_profile.ExecutableName}: {parsed.Error}");
            _diagnostics.WriteLine();
            WriteUsage(_diagnostics);
            return ExitCode.Error;
        }

        var options = parsed.Options;
        if (options.Help)
        {
            WriteUsageToStdout();
            return ExitCode.Success;
        }

        if (options.Version)
        {
            WriteStdout($"{_profile.ExecutableName} {GetVersion()}{Environment.NewLine}");
            return ExitCode.Success;
        }

        return options.Command switch
        {
            CliCommand.Detect => RunDetect(),
            CliCommand.Info => RunInfo(options),
            CliCommand.Render => RunRender(options),
            _ => ExitCode.Error,
        };
    }

    /// <summary>
    /// Выводит характеристику об окружении, используемом терминале, настройках из <see cref="CliOptions"/>
    /// По сути внутри из полезного очень много `writer.WriteLine()`
    /// </summary>
    private int RunDetect()
    {
        var capabilities = TerminalDetector.Detect(_environment);

        using var writer = OpenStdoutWriter();
        writer.WriteLine($"{_profile.ExecutableName} — {_profile.DisplayName}");
        writer.WriteLine($"Терминал: {capabilities.Summary}");
        writer.WriteLine($"Поддержка Sixel: {(capabilities.SupportsSixel ? "да" : "нет")}");

        if (capabilities.DetectionSource is not null)
        {
            writer.WriteLine($"Источник: {capabilities.DetectionSource}");
        }

        writer.WriteLine(
            $"Целевой терминал этого CLI: {(_profile.TargetKind == capabilities.Kind ? "да" : "нет")}");

        if (capabilities.Warnings.Count > 0)
        {
            writer.WriteLine("Предупреждения:");
            foreach (var warning in capabilities.Warnings)
            {
                writer.WriteLine($"  - {warning}");
            }
        }

        return capabilities.SupportsSixel ? ExitCode.Success : ExitCode.UnsupportedTerminal;
    }

    /// <summary>
    /// Рассказывает инфу об изображении (путь надо передать при запуске)
    /// </summary>
    private int RunInfo(CliOptions options)
    {
        var limits = GetLimits(options);
        LoadedImage loaded;
        try
        {
            loaded = ImageLoader.Load(options.ImagePath!, limits.Width, limits.Height);
        }
        catch (Exception exception) when (IsImageError(exception))
        {
            return HandleImageError(exception);
        }
        catch (Exception exception) when (IsIoError(exception))
        {
            return HandleIoError(exception);
        }

        var quantized = ColorQuantizer.Quantize(loaded.Image, new QuantizationOptions
        {
            MaxColors = options.Colors,
            Dither = options.Dither,
        });

        using var writer = OpenStdoutWriter();
        writer.WriteLine($"Файл: {options.ImagePath}");
        writer.WriteLine($"Формат: {loaded.FormatName}");
        writer.WriteLine($"Исходный размер: {loaded.OriginalWidth}x{loaded.OriginalHeight}");
        writer.WriteLine(
            $"Размер вывода: {loaded.Image.Width}x{loaded.Image.Height}" +
            (loaded.WasResized ? " (уменьшено)" : string.Empty));
        writer.WriteLine(
            $"Цветов после квантования: {quantized.Palette.Count} " +
            $"(лимит {options.Colors}, дизеринг: {(options.Dither ? "вкл" : "выкл")})");

        return ExitCode.Success;
    }

    /// <summary>
    /// Рендерит картинку в Sixel и выводит или в Stdout, или в файл (опция -o)
    /// </summary>
    private int RunRender(CliOptions options)
    {
        var toStdout = options.OutputPath is null or "-";
        TerminalCapabilities? capabilities = null;

        // Проверяем возможности терминала (если --force, то работоспособность на совести пользователя)
        if (toStdout && !options.Force)
        {
            capabilities = TerminalDetector.Detect(_environment);
            if (!capabilities.SupportsSixel)
            {
                _diagnostics.WriteLine(
                    $"{_profile.ExecutableName}: терминал не поддерживает Sixel.");
                _diagnostics.WriteLine(
                    "  Используйте -o <file>, чтобы сохранить поток, или --force, если уверены.");
                return ExitCode.UnsupportedTerminal;
            }

            foreach (var warning in capabilities.Warnings)
            {
                _diagnostics.WriteLine($"{_profile.ExecutableName}: {warning}");
            }

            if (capabilities.Kind != _profile.TargetKind)
            {
                _diagnostics.WriteLine(
                    $"{_profile.ExecutableName}: обнаружен {capabilities.Kind}, " +
                    $"а CLI рассчитан на {_profile.DisplayName}; вывод может отличаться.");
            }
        }

        var limits = GetLimits(options);
        LoadedImage loaded;
        try
        {
            // 1-ая важная операция - загрузка изображения
            loaded = ImageLoader.Load(options.ImagePath!, limits.Width, limits.Height);
        }
        catch (Exception exception) when (IsImageError(exception))
        {
            return HandleImageError(exception);
        }
        catch (Exception exception) when (IsIoError(exception))
        {
            return HandleIoError(exception);
        }

        if (loaded.WasResized)
        {
            _diagnostics.WriteLine(
                $"{_profile.ExecutableName}: изображение уменьшено до " +
                $"{loaded.Image.Width}x{loaded.Image.Height}.");
        }

        var tooLarge = loaded.Image.Width > _profile.MaxWidth ||
                       loaded.Image.Height > _profile.MaxHeight;

        if (tooLarge)
        {
            var message =
                $"размер {loaded.Image.Width}x{loaded.Image.Height} больше рекомендуемого " +
                $"{_profile.MaxWidth}x{_profile.MaxHeight} для {_profile.DisplayName}.";

            if (options.Strict)
            {
                _diagnostics.WriteLine($"{_profile.ExecutableName}: {message}");
                _diagnostics.WriteLine("  Укажите --width/--height или уберите --strict.");
                return ExitCode.TooLarge;
            }

            _diagnostics.WriteLine($"{_profile.ExecutableName}: предупреждение: {message}");
        }

        var encoder = new SixelEncoder(new SixelEncoderOptions
        {
            MaxColors = options.Colors,
            Dither = options.Dither,
        });

        try
        {
            if (toStdout)
            {
                // 2-ая важная операция - отдаем изображение в ядро
                encoder.Encode(loaded.Image, _standardOutput);
                _standardOutput.Flush();
                return ExitCode.Success;
            }

            var outputPath = options.OutputPath!;
            using (var file = new FileStream(
                       outputPath,
                       FileMode.Create,
                       FileAccess.Write,
                       FileShare.None,
                       bufferSize: 64 * 1024,
                       FileOptions.SequentialScan))
            {
                // 2-ая важная операция - отдаем изображение в ядро
                encoder.Encode(loaded.Image, file);
                _diagnostics.WriteLine(
                    $"{_profile.ExecutableName}: записано {file.Length} байт в {outputPath}");
            }

            return ExitCode.Success;
        }
        catch (IOException exception)
        {
            // Сюда же попадает SIGPIPE/EPIPE при `| head -c 100`: не показываем
            // стек-трейс, просто завершаемся с общей ошибкой.
            if (!toStdout)
            {
                _diagnostics.WriteLine($"{_profile.ExecutableName}: ошибка записи: {exception.Message}");
            }

            return ExitCode.Error;
        }
        catch (UnauthorizedAccessException exception)
        {
            _diagnostics.WriteLine($"{_profile.ExecutableName}: ошибка записи: {exception.Message}");
            return ExitCode.Error;
        }
    }

    private (int? Width, int? Height) GetLimits(CliOptions options)
    {
        if (options.Width.HasValue || options.Height.HasValue)
        {
            return (options.Width, options.Height);
        }

        if (_profile.DownscaleByDefault && options.Downscale)
        {
            return (_profile.MaxWidth, _profile.MaxHeight);
        }

        return (null, null);
    }

    private int HandleImageError(Exception exception)
    {
        _diagnostics.WriteLine($"{_profile.ExecutableName}: некорректное изображение: {exception.Message}");
        return ExitCode.InvalidImage;
    }

    private int HandleIoError(Exception exception)
    {
        _diagnostics.WriteLine($"{_profile.ExecutableName}: ошибка ввода-вывода: {exception.Message}");
        return ExitCode.Error;
    }

    private static bool IsIoError(Exception exception)
        => exception is IOException or UnauthorizedAccessException;

    private static bool IsImageError(Exception exception)
        => exception is UnknownImageFormatException or InvalidImageContentException or NotSupportedException;

    private StreamWriter OpenStdoutWriter()
        => new StreamWriter(
            _standardOutput,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            bufferSize: 4096,
            leaveOpen: true)
        {
            AutoFlush = true,
        };

    private void WriteStdout(string text)
    {
        using var writer = OpenStdoutWriter();
        writer.Write(text);
    }

    private void WriteUsageToStdout()
    {
        using var writer = OpenStdoutWriter();
        WriteUsage(writer);
    }

    private void WriteUsage(TextWriter writer)
    {
        var downscale = _profile.DownscaleByDefault
            ? $"--no-downscale       не уменьшать автоматически до {_profile.MaxWidth}x{_profile.MaxHeight}\n" +
              $"--strict             exit 4, если картинка больше {_profile.MaxWidth}x{_profile.MaxHeight}\n"
            : $"                     (автоуменьшение для этого CLI выключено; практический лимит {_profile.MaxWidth}x{_profile.MaxHeight})\n" +
              $"--strict             exit 4, если картинка больше {_profile.MaxWidth}x{_profile.MaxHeight}\n";

        writer.WriteLine($"{_profile.ExecutableName} — Sixel для {_profile.DisplayName}");
        writer.WriteLine();
        writer.WriteLine("Использование:");
        writer.WriteLine($"  {_profile.ExecutableName} detect");
        writer.WriteLine($"  {_profile.ExecutableName} info <image> [--width N] [--height N] [--colors N] [--no-dither]");
        writer.WriteLine(
            $"  {_profile.ExecutableName} render <image> [-o <file>] [--width N] [--height N] " +
            "[--colors N] [--no-dither] [--no-downscale] [--strict] [--force]");
        writer.WriteLine();
        writer.WriteLine("Команды:");
        writer.WriteLine("  detect   проверить окружение и поддержку Sixel");
        writer.WriteLine("  info     показать формат, размеры и число цветов после квантования");
        writer.WriteLine("  render   вывести Sixel в stdout (или в файл через -o)");
        writer.WriteLine();
        writer.WriteLine("Опции:");
        writer.WriteLine("  -o, --output <file>  писать поток в файл (не в stdout)");
        writer.WriteLine("  --width <px>         максимальная ширина, пропорции сохраняются");
        writer.WriteLine("  --height <px>        максимальная высота, пропорции сохраняются");
        writer.WriteLine("  --colors <1..256>    максимальное число цветов (по умолчанию 256)");
        writer.WriteLine("  --no-dither          отключить дизеринг Floyd–Steinberg");
        writer.Write(downscale);
        writer.WriteLine("  --force              игнорировать detection при выводе в stdout");
        writer.WriteLine("  -h, --help           эта справка");
        writer.WriteLine("  --version            версия");
        writer.WriteLine();
        writer.WriteLine(
            "Exit codes: 0 — успех, 1 — ошибка, 2 — нет поддержки Sixel, " +
            "3 — некорректное изображение, 4 — слишком большая картинка.");
    }

    private static string GetVersion()
        => typeof(CliApplication).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
}
