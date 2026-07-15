namespace HermesAnywhere.Models;

public sealed class ManagerConfig
{
    public int SchemaVersion { get; set; } = 1;
    public string InstallRoot { get; set; } = "";
    public string DataRoot { get; set; } = "";
    public string CacheRoot { get; set; } = "";
    public string ManifestUrl { get; set; } = "https://example.invalid/hermes-anywhere/manifest.json";
    public string TrustedManifestKeyPath { get; set; } = "";
    public bool KeepDownloadedPackages { get; set; }
    public bool RequirePortablePaths { get; set; } = true;
    public bool CheckUpdatesOnLaunch { get; set; } = true;
    public string Language { get; set; } = "auto";
    public bool FirstRunCompleted { get; set; }
}
