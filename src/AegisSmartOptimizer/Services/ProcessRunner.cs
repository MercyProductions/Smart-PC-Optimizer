using System.Diagnostics;
using System.Text;

namespace AegisSmartOptimizer.Services;

public sealed class ProcessRunner
{
    public async Task<(int ExitCode, string Output)> RunAsync(string fileName, string arguments, int timeoutMilliseconds = 120000)
    {
        var output = new StringBuilder();
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                output.AppendLine(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                output.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeout = new CancellationTokenSource(timeoutMilliseconds);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Best effort only.
            }

            output.AppendLine("Command timed out and was stopped by Aegis.");
            return (-1, output.ToString());
        }

        return (process.ExitCode, output.ToString());
    }

    public Task<(int ExitCode, string Output)> RunPowerShellAsync(string script, int timeoutMilliseconds = 120000)
    {
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        return RunAsync("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encoded}", timeoutMilliseconds);
    }
}
