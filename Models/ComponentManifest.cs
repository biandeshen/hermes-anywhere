namespace HermesAnywhere.Models;

public sealed class ReleaseManifest
{
    public int SchemaVersion { get; set; } = 1;
    public string Channel { get; set; } = "stable";
    public List<ReleaseComponent> Components { get; set; } = [];
}

public sealed class ReleaseComponent
{
    public string Id { get; set; } = "";
    public string Version { get; set; } = "";
    public string Url { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long Size { get; set; }
    public bool Required { get; set; } = true;
}

