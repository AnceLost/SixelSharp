using System.Diagnostics;
using System.Text;

namespace Sixel.Cli.Tests;

public class ProcessIntegrationTests
{
    private static readonly byte[] SixelHeader = [0x1B, 0x50, 0x71];
    private static readonly byte[] SixelTerminator = [0x1B, 0x5C];
    private static readonly string RepoRoot = FindRepoRoot();
    private static readonly string Configuration = AppContext.BaseDirectory
        .Split(Path.DirectorySeparatorChar)
        .Contains("Release") ? "Release" : "Debug";

    private static string VscodeCli => Path.Combine(
        RepoRoot, "src", "Sixel.Cli.VsCodeLinux", "bin", Configuration, "net10.0", "sixel-vscode.dll");

    private static string Sample => Path.Combine(RepoRoot, "samples", "two-colors.png");

    [Fact]
    public async Task Render_AsProcess_WritesValidSixelToStdout()
    {
        var result = await RunAsync(VscodeCli, ["render", Sample], environment =>
        {
            environment.Environment.Remove("KITTY_WINDOW_ID");
            environment.Environment.Remove("WT_SESSION");
            environment.Environment["TERM_PROGRAM"] = "vscode";
        });

        Assert.Equal(0, result.ExitCode);
        Assert.True(result.StandardOutput.AsSpan().StartsWith(SixelHeader));
        Assert.True(result.StandardOutput.AsSpan().EndsWith(SixelTerminator));
        Assert.NotEqual((byte)'\n', result.StandardOutput[^1]);
    }

    [Fact]
    public async Task Detect_AsProcess_ReturnsTwoForKitty()
    {
        var result = await RunAsync(VscodeCli, ["detect"], environment =>
        {
            environment.Environment.Remove("TERM_PROGRAM");
            environment.Environment.Remove("WT_SESSION");
            environment.Environment["KITTY_WINDOW_ID"] = "1";
        });

        Assert.Equal(2, result.ExitCode);
        var text = Encoding.UTF8.GetString(result.StandardOutput);
        Assert.Contains("Поддержка Sixel: нет", text);
    }

    [Fact]
    public async Task Render_AsProcess_ToFile_WorksInKitty()
    {
        var outputPath = Path.Combine(Path.GetTempPath(), "sixel-integration-" + Guid.NewGuid().ToString("N") + ".six");
        try
        {
            var result = await RunAsync(VscodeCli, ["render", Sample, "-o", outputPath], environment =>
            {
                environment.Environment.Remove("TERM_PROGRAM");
                environment.Environment.Remove("WT_SESSION");
                environment.Environment["KITTY_WINDOW_ID"] = "1";
            });

            Assert.Equal(0, result.ExitCode);
            Assert.Empty(result.StandardOutput);
            var bytes = await File.ReadAllBytesAsync(outputPath);
            Assert.True(bytes.AsSpan().StartsWith(SixelHeader));
            Assert.True(bytes.AsSpan().EndsWith(SixelTerminator));
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    [Fact]
    public async Task InvalidImage_AsProcess_ReturnsThree()
    {
        var path = Path.Combine(Path.GetTempPath(), "sixel-broken-" + Guid.NewGuid().ToString("N") + ".png");
        await File.WriteAllTextAsync(path, "not an image");
        try
        {
            var result = await RunAsync(VscodeCli, ["render", path, "--force"], _ => { });

            Assert.Equal(3, result.ExitCode);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task<ProcessResult> RunAsync(
        string dllPath,
        string[] args,
        Action<ProcessStartInfo> configureEnvironment)
    {
        Assert.True(File.Exists(dllPath), $"CLI не собран: {dllPath}");

        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = RepoRoot,
        };
        startInfo.ArgumentList.Add(dllPath);
        foreach (var argument in args)
        {
            startInfo.ArgumentList.Add(argument);
        }

        configureEnvironment(startInfo);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var stdoutTask = ReadAllBytesAsync(process.StandardOutput.BaseStream);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellation.Token);

        try
        {
            await process.WaitForExitAsync(cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return new ProcessResult(
            process.ExitCode,
            await stdoutTask,
            await stderrTask);
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream)
    {
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Sixel.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Не найден корень репозитория (Sixel.sln).");
    }

    private sealed record ProcessResult(int ExitCode, byte[] StandardOutput, string StandardError);
}
