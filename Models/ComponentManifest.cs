namespace HermesAnywhere.Models;

public sealed class ReleaseManifest
{
    public int SchemaVersion { get; set; } = 1;
    public string Channel { get; set; } = "stable";
    public string ReleaseId { get; set; } = "";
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
    public string ArchiveType { get; set; } = "zip";
    public string TargetPath { get; set; } = ".";
}

public sealed record InstallProgress(string Stage, string Detail, double Percent);

public sealed class SignedManifestEnvelope
{
    public int SchemaVersion { get; set; } = 1;
    public string Algorithm { get; set; } = "ECDSA-P256-SHA256";
    public string KeyId { get; set; } = "";
    public string Payload { get; set; } = "";
    public string Signature { get; set; } = "";
}
