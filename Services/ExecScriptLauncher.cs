using System.Diagnostics;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ExecScriptLauncher : IExecScriptLauncher
{
    public async Task<ExecScriptProcessResult> LaunchAsync(
        ScriptLaunchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var startedAt = DateTimeOffset.Now;
        var resultDirectory = Path.Combine(Path.GetTempPath(), "ChatABC", "exec-script", Guid.NewGuid().ToString("N"));
        var resultPath = Path.Combine(resultDirectory, "result.json");

        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            WorkingDirectory = Path.GetDirectoryName(request.ScriptPath)!,
            UseShellExecute = false,
            CreateNoWindow = false,
            WindowStyle = ProcessWindowStyle.Normal
        };
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-ExecutionPolicy");
        startInfo.ArgumentList.Add("Bypass");
        startInfo.ArgumentList.Add("-File");
        startInfo.ArgumentList.Add(request.ScriptPath);
        try
        {
            Directory.CreateDirectory(resultDirectory);
            startInfo.Environment["CHATABC_RESULT_PATH"] = resultPath;
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new ExecScriptProcessResult(
                    false,
                    null,
                    "PowerShell konnte nicht gestartet werden.",
                    startedAt,
                    DateTimeOffset.Now);
            }

            await process.WaitForExitAsync(cancellationToken);
            return new ExecScriptProcessResult(
                true,
                process.ExitCode,
                null,
                startedAt,
                DateTimeOffset.Now)
            {
                VerificationDetails = ExecScriptReport.Read(resultPath, request.ExpectedWorkspaceRoot)
            };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new ExecScriptProcessResult(
                false,
                null,
                exception.Message,
                startedAt,
                DateTimeOffset.Now);
        }
        finally
        {
            // Never recurse into script-created directories or follow script-created links.
            try
            {
                if (Directory.Exists(resultDirectory) &&
                    (File.GetAttributes(resultDirectory) & FileAttributes.ReparsePoint) == 0)
                {
                    File.Delete(resultPath);
                    Directory.Delete(resultDirectory, recursive: false);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
