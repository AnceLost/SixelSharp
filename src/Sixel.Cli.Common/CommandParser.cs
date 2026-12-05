using System.Globalization;

namespace Sixel.Cli.Common;

/// <summary>
/// Ручной парсер аргументов. System.CommandLine сознательно не используется.
/// </summary>
public static class CommandParser
{
    public static ParseResult Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var options = new CliOptions();
        var index = 0;
        var commandSeen = false;
        var positionalOnly = false;

        while (index < args.Length)
        {
            var token = args[index];

            if (!positionalOnly && token == "--")
            {
                positionalOnly = true;
                index++;
                continue;
            }

            if (!positionalOnly && IsHelp(token))
            {
                return Success(options with { Help = true });
            }

            if (!positionalOnly && token is "--version")
            {
                return Success(options with { Version = true });
            }

            if (!commandSeen)
            {
                if (!positionalOnly && token.StartsWith('-'))
                {
                    return Failure("ожидалась команда detect, info или render.");
                }

                var command = token.ToLowerInvariant() switch
                {
                    "detect" => CliCommand.Detect,
                    "info" => CliCommand.Info,
                    "render" => CliCommand.Render,
                    _ => CliCommand.None,
                };

                if (command == CliCommand.None)
                {
                    return Failure($"неизвестная команда '{token}'. Ожидалось detect, info или render.");
                }

                options = options with { Command = command };
                commandSeen = true;
                index++;
                continue;
            }

            if (!positionalOnly && TrySplitOption(token, out var name, out var inlineValue))
            {
                switch (name)
                {
                    case "-o":
                    case "--output":
                        if (!TryTakeValue(args, ref index, inlineValue, out var output, out var error))
                        {
                            return Failure(error!);
                        }

                        options = options with { OutputPath = output };
                        break;

                    case "--width":
                        if (!TryTakeInt(args, ref index, inlineValue, out var width, out error))
                        {
                            return Failure(error!);
                        }

                        if (width <= 0)
                        {
                            return Failure("--width должен быть положительным.");
                        }

                        options = options with { Width = width };
                        break;

                    case "--height":
                        if (!TryTakeInt(args, ref index, inlineValue, out var height, out error))
                        {
                            return Failure(error!);
                        }

                        if (height <= 0)
                        {
                            return Failure("--height должен быть положительным.");
                        }

                        options = options with { Height = height };
                        break;

                    case "--colors":
                        if (!TryTakeInt(args, ref index, inlineValue, out var colors, out error))
                        {
                            return Failure(error!);
                        }

                        if (colors is < 1 or > 256)
                        {
                            return Failure("--colors должен быть в диапазоне 1..256.");
                        }

                        options = options with { Colors = colors };
                        break;

                    case "--no-dither":
                        options = options with { Dither = false };
                        break;

                    case "--no-downscale":
                        options = options with { Downscale = false };
                        break;

                    case "--strict":
                        options = options with { Strict = true };
                        break;

                    case "--force":
                        options = options with { Force = true };
                        break;

                    default:
                        return Failure($"неизвестная опция '{token}'.");
                }

                index++;
                continue;
            }

            if (options.ImagePath is not null)
            {
                return Failure($"лишний аргумент '{token}'.");
            }

            options = options with { ImagePath = token };
            index++;
        }

        if (!commandSeen)
        {
            return Failure("не указана команда. Ожидалось detect, info или render.");
        }

        return Validate(options);
    }

    private static ParseResult Validate(CliOptions options)
    {
        switch (options.Command)
        {
            case CliCommand.Detect:
                if (options.ImagePath is not null)
                {
                    return Failure("команда detect не принимает изображение.");
                }

                if (options.OutputPath is not null || options.Width is not null ||
                    options.Height is not null || options.Strict || options.Force ||
                    !options.Dither || !options.Downscale || options.Colors != 256)
                {
                    return Failure("опции render не применимы к команде detect.");
                }

                break;

            case CliCommand.Info:
                if (options.ImagePath is null)
                {
                    return Failure("команда info требует путь к изображению.");
                }

                if (options.OutputPath is not null || options.Strict || options.Force)
                {
                    return Failure("опции -o, --strict и --force применимы только к render.");
                }

                break;

            case CliCommand.Render:
                if (options.ImagePath is null)
                {
                    return Failure("команда render требует путь к изображению.");
                }

                break;

            default:
                return Failure("не указана команда.");
        }

        return Success(options);
    }

    private static bool TrySplitOption(string token, out string name, out string? inlineValue)
    {
        inlineValue = null;
        if (!token.StartsWith('-'))
        {
            name = string.Empty;
            return false;
        }

        var equals = token.IndexOf('=');
        if (equals > 0)
        {
            name = token[..equals];
            inlineValue = token[(equals + 1)..];
            return true;
        }

        name = token;
        return true;
    }

    private static bool TryTakeValue(
        string[] args,
        ref int index,
        string? inlineValue,
        out string value,
        out string? error)
    {
        if (inlineValue is not null)
        {
            value = inlineValue;
            error = string.IsNullOrEmpty(value) ? "пустое значение опции." : null;
            return error is null;
        }

        if (index + 1 >= args.Length)
        {
            value = string.Empty;
            error = $"опция '{args[index]}' требует значение.";
            return false;
        }

        index++;
        value = args[index];
        error = null;
        return true;
    }

    private static bool TryTakeInt(
        string[] args,
        ref int index,
        string? inlineValue,
        out int value,
        out string? error)
    {
        if (!TryTakeValue(args, ref index, inlineValue, out var text, out error))
        {
            value = 0;
            return false;
        }

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            error = $"'{text}' не является целым числом.";
            return false;
        }

        return true;
    }

    private static bool IsHelp(string token) => token is "-h" or "--help" or "-?";

    private static ParseResult Success(CliOptions options) => new(options, null);

    private static ParseResult Failure(string error) => new(new CliOptions(), error);
}
