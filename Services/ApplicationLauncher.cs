using System.Diagnostics;

namespace ChatABC.Services;

public sealed class ApplicationLauncher : IApplicationLauncher
{
    public void Launch(string executablePath)
    {
        if (!File.Exists(executablePath) || !Path.GetExtension(executablePath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new FileNotFoundException("Die eindeutig bestimmte Debug-EXE ist nicht mehr vorhanden.", executablePath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = Path.GetDirectoryName(executablePath)!,
            UseShellExecute = true
        });
    }
}
