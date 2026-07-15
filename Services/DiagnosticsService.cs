using System.Text.RegularExpressions;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed partial class DiagnosticsService
{
    public async Task<DiagnosticReport> RunAsync(ManagerConfig config, CancellationToken cancellationToken = default)
    {
        var report = new DiagnosticReport();
        var installRoot = Path.GetFullPath(config.InstallRoot);
        CheckDrive(report, "Installation storage", installRoot, config.RequirePortablePaths);
        CheckDrive(report, "Personal data storage", config.DataRoot, config.RequirePortablePaths);
        CheckDrive(report, "Download cache storage", config.CacheRoot, config.RequirePortablePaths);
        CheckFile(report, "Portable launcher", Path.Combine(installRoot, "hermes.bat"));
        CheckFile(report, "Path repair tool", Path.Combine(installRoot, "Repair-Portable-Venv.ps1"));
        CheckFile(report, "Portable path configuration", Path.Combine(installRoot, "hermes-anywhere.paths.cmd"));

        var launcher = Path.Combine(installRoot, "hermes.bat");
        if (File.Exists(launcher))
        {
            var content = await File.ReadAllTextAsync(launcher, cancellationToken);
            Add(report, "Relative-root launcher integration",
                content.Contains("%~dp0", StringComparison.OrdinalIgnoreCase) && content.Contains("hermes-anywhere.paths.cmd", StringComparison.OrdinalIgnoreCase),
                "Launcher resolves its own location and loads Hermes Anywhere paths.",
                "Launcher does not contain the expected relative-root integration.");
        }

        var python = Path.Combine(config.DataRoot, "hermes-home", "hermes-agent", "venv", "Scripts", "python.exe");
        CheckFile(report, "Bundled Agent Python", python);
        var pyvenv = Path.Combine(config.DataRoot, "hermes-home", "hermes-agent", "venv", "pyvenv.cfg");
        if (File.Exists(pyvenv))
        {
            var staleRoots = DrivePathRegex().Matches(await File.ReadAllTextAsync(pyvenv, cancellationToken))
                .Select(match => match.Value).Where(path => !path.StartsWith(installRoot, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            report.Checks.Add(staleRoots.Count == 0
                ? new("Virtual environment paths", DiagnosticLevel.Pass, "No stale absolute bundle path detected in pyvenv.cfg.")
                : new("Virtual environment paths", DiagnosticLevel.Warning, "Repair is recommended after moving drives: " + string.Join(", ", staleRoots.Select(Path.GetPathRoot))));
        }

        CheckWritable(report, "Installation directory writable", installRoot);
        CheckWritable(report, "Data directory writable", config.DataRoot);
        CheckWritable(report, "Cache directory writable", config.CacheRoot);
        return report;
    }

    private static void CheckDrive(DiagnosticReport report, string name, string path, bool warnSystemDrive)
    {
        try
        {
            var full = Path.GetFullPath(path);
            var root = Path.GetPathRoot(full)!;
            var drive = new DriveInfo(root);
            var systemRoot = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            var detail = $"{full} | {drive.DriveType} | {drive.AvailableFreeSpace / 1024d / 1024d / 1024d:F1} GiB free";
            var level = warnSystemDrive && string.Equals(root, systemRoot, StringComparison.OrdinalIgnoreCase) ? DiagnosticLevel.Warning : DiagnosticLevel.Pass;
            report.Checks.Add(new(name, level, detail));
        }
        catch (Exception ex) { report.Checks.Add(new(name, DiagnosticLevel.Fail, ex.Message)); }
    }

    private static void CheckFile(DiagnosticReport report, string name, string path) =>
        report.Checks.Add(File.Exists(path) ? new(name, DiagnosticLevel.Pass, path) : new(name, DiagnosticLevel.Fail, $"Missing: {path}"));

    private static void CheckWritable(DiagnosticReport report, string name, string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            var probe = Path.Combine(path, $".hermes-write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "test");
            File.Delete(probe);
            report.Checks.Add(new(name, DiagnosticLevel.Pass, Path.GetFullPath(path)));
        }
        catch (Exception ex) { report.Checks.Add(new(name, DiagnosticLevel.Fail, ex.Message)); }
    }

    private static void Add(DiagnosticReport report, string name, bool passed, string success, string failure) =>
        report.Checks.Add(new(name, passed ? DiagnosticLevel.Pass : DiagnosticLevel.Fail, passed ? success : failure));

    [GeneratedRegex(@"[A-Za-z]:\\[^\r\n]+", RegexOptions.CultureInvariant)]
    private static partial Regex DrivePathRegex();
}
