using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public static class FirstRunSetupService
{
    public static bool IsExistingBundle(string root) =>
        File.Exists(Path.Combine(root, "hermes.bat")) &&
        Directory.Exists(Path.Combine(root, "Hermes"));

    public static void Configure(ManagerConfig config, string root)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
        config.InstallRoot = fullRoot;
        config.DataRoot = Path.Combine(fullRoot, "workspace");
        config.CacheRoot = Path.Combine(fullRoot, "downloads");
        config.FirstRunCompleted = true;
    }
}
