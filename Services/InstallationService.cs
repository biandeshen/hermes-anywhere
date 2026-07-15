using System.Diagnostics;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed class InstallationService
{
    public async Task<InstallationStatus> InspectAsync(string root)
    {
        root = Path.GetFullPath(root);
        var desktop = Path.Combine(root, "Hermes", "Hermes.exe");
        var python = Path.Combine(root, "workspace", "hermes-home", "hermes-agent", "venv", "Scripts", "python.exe");
        var installed = File.Exists(desktop) && File.Exists(python);
        var systemRoot = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? "C:\\";
        var onSystemDrive = root.StartsWith(systemRoot, StringComparison.OrdinalIgnoreCase);

        if (!installed)
            return new(false, root, "—", "—", "—", "Not installed", onSystemDrive);

        var agentVersion = await RunAndCaptureAsync(python, "-m hermes_cli.main --version", Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(python)))!);
        var pythonVersion = await RunAndCaptureAsync(python, "--version", root);
        var desktopVersion = FileVersionInfo.GetVersionInfo(desktop).FileVersion ?? "Installed";
        var agentLine = agentVersion.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Unknown";
        return new(true, root, desktopVersion, agentLine, pythonVersion.Trim(), "Ready", onSystemDrive);
    }

    public void Launch(string root) => Start(Path.Combine(root, "hermes.bat"), root);

    public void Repair(string root) => StartPowerShell(Path.Combine(root, "Repair-Portable-Venv.ps1"), root);

    public void Update(string root) => StartPowerShell(Path.Combine(root, "Update-Portable-Hermes.ps1"), root);

    public void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }

    private static void Start(string file, string root)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Required launcher was not found.", file);
        Process.Start(new ProcessStartInfo(file) { WorkingDirectory = root, UseShellExecute = true });
    }

    private static void StartPowerShell(string script, string root)
    {
        if (!File.Exists(script)) throw new FileNotFoundException("Required management script was not found.", script);
        Process.Start(new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\" -BundleRoot \"{root}\"")
        {
            WorkingDirectory = root,
            UseShellExecute = true
        });
    }

    private static async Task<string> RunAndCaptureAsync(string file, string arguments, string workingDirectory)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(file, arguments)
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };
        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return string.IsNullOrWhiteSpace(output) ? error : output;
    }
}

