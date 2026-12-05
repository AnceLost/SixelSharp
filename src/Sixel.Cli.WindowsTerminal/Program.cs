using System.Text;
using Sixel.Cli.Common;

try
{
    Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
}
catch (IOException)
{
    // Перенаправленный вывод: кодировка консоли не важна.
}

var application = new CliApplication(CliProfile.WindowsTerminal, Console.OpenStandardOutput(), Console.Error);

try
{
    return application.Run(args);
}
catch (IOException)
{
    // SIGPIPE / закрытый пайп: без стек-трейса.
    return ExitCode.Error;
}
catch (Exception exception)
{
    Console.Error.WriteLine($"sixel-wt: {exception.Message}");
    return ExitCode.Error;
}
