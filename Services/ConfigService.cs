using System.Text.Json;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _configPath;

    public ConfigService()
    {
        _configPath = Path.Combine(AppContext.BaseDirectory, "config", "manager.json");
    }

    public ManagerConfig Load()
    {
        if (File.Exists(_configPath))
        {
            var stored = JsonSerializer.Deserialize<ManagerConfig>(File.ReadAllText(_configPath), JsonOptions) ?? new();
            stored.InstallRoot = ResolvePortablePath(stored.InstallRoot);
            stored.DataRoot = ResolvePortablePath(stored.DataRoot);
            stored.CacheRoot = ResolvePortablePath(stored.CacheRoot);
            return stored;
        }

        var root = FindExistingBundle(AppContext.BaseDirectory) ?? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        return new ManagerConfig
        {
            InstallRoot = root,
            DataRoot = Path.Combine(root, "workspace"),
            CacheRoot = Path.Combine(root, "downloads")
        };
    }

    public void Save(ManagerConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_configPath)!);
        var temp = _configPath + ".new";
        var stored = new ManagerConfig
        {
            SchemaVersion = config.SchemaVersion,
            InstallRoot = ToPortablePath(config.InstallRoot),
            DataRoot = ToPortablePath(config.DataRoot),
            CacheRoot = ToPortablePath(config.CacheRoot),
            ManifestUrl = config.ManifestUrl,
            KeepDownloadedPackages = config.KeepDownloadedPackages,
            RequirePortablePaths = config.RequirePortablePaths,
            CheckUpdatesOnLaunch = config.CheckUpdatesOnLaunch
        };
        File.WriteAllText(temp, JsonSerializer.Serialize(stored, JsonOptions));
        File.Move(temp, _configPath, true);
    }

    private static string ResolvePortablePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return AppContext.BaseDirectory;
        if (path.StartsWith("{APP}", StringComparison.OrdinalIgnoreCase))
            path = path[5..].TrimStart('\\', '/');
        return Path.GetFullPath(path, AppContext.BaseDirectory);
    }

    private static string ToPortablePath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var appRoot = Path.GetFullPath(AppContext.BaseDirectory);
        if (!string.Equals(Path.GetPathRoot(fullPath), Path.GetPathRoot(appRoot), StringComparison.OrdinalIgnoreCase))
            return fullPath;

        var relative = Path.GetRelativePath(appRoot, fullPath);
        return relative == "." ? "{APP}" : $"{{APP}}\\{relative}";
    }

    private static string? FindExistingBundle(string start)
    {
        var current = new DirectoryInfo(start);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "hermes.bat")) &&
                Directory.Exists(Path.Combine(current.FullName, "Hermes")))
                return current.FullName;
            current = current.Parent;
        }
        return null;
    }
}
