using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using HermesAnywhere.Models;
using HermesAnywhere.Services;

if (args.Length == 2 && args[0] == "--launch-smoke")
{
    new InstallationService().Launch(args[1]);
    Console.WriteLine("Hermes launch request sent through InstallationService.");
    return;
}

var root = Path.Combine(Path.GetTempPath(), "HermesAnywhereSelfTest", Guid.NewGuid().ToString("N"));
var install = Path.Combine(root, "install");
var cache = Path.Combine(root, "cache");
Directory.CreateDirectory(root);

try
{
    var package = CreateZip(("Hermes/Hermes.exe", "portable-binary"), ("hermes.bat", "@echo portable"));
    var component = new ReleaseComponent
    {
        Id = "core",
        Version = "1.0.0",
        Url = "https://packages.example/core.zip",
        Sha256 = Convert.ToHexString(SHA256.HashData(package)),
        Size = package.Length,
        TargetPath = "."
    };
    var manifest = new ReleaseManifest { ReleaseId = "self-test", Components = [component] };
    var installer = new PackageInstallerService(new HttpClient(new StaticHandler(package)));
    await installer.InstallAsync(manifest, install, cache, false);
    Assert(File.ReadAllText(Path.Combine(install, "Hermes", "Hermes.exe")) == "portable-binary", "verified package installs");

    File.WriteAllText(Path.Combine(install, "hermes.bat"), "original");
    component.Sha256 = new string('0', 64);
    var rejected = false;
    try { await installer.InstallAsync(manifest, install, cache, false); }
    catch (InvalidDataException) { rejected = true; }
    Assert(rejected, "bad SHA-256 is rejected");
    Assert(File.ReadAllText(Path.Combine(install, "hermes.bat")) == "original", "failed verification leaves installation untouched");

    using var signingKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    var publicKeyPath = Path.Combine(root, "trusted.pem");
    await File.WriteAllTextAsync(publicKeyPath, signingKey.ExportSubjectPublicKeyInfoPem());
    var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    var payload = JsonSerializer.SerializeToUtf8Bytes(manifest, options);
    var envelope = new SignedManifestEnvelope
    {
        KeyId = "self-test",
        Payload = Convert.ToBase64String(payload),
        Signature = Convert.ToBase64String(signingKey.SignData(payload, HashAlgorithmName.SHA256))
    };
    var signedJson = JsonSerializer.SerializeToUtf8Bytes(envelope, options);
    var verified = await new ManifestService(new HttpClient(new StaticHandler(signedJson)))
        .FetchAsync("https://packages.example/manifest.signed.json", publicKeyPath);
    Assert(verified.ReleaseId == manifest.ReleaseId, "valid manifest signature is accepted");

    envelope.Payload = Convert.ToBase64String(payload.Concat([(byte)0]).ToArray());
    var tamperedJson = JsonSerializer.SerializeToUtf8Bytes(envelope, options);
    var tamperedRejected = false;
    try
    {
        await new ManifestService(new HttpClient(new StaticHandler(tamperedJson)))
            .FetchAsync("https://packages.example/manifest.signed.json", publicKeyPath);
    }
    catch (InvalidDataException) { tamperedRejected = true; }
    Assert(tamperedRejected, "tampered manifest payload is rejected");

    var diagnosticData = Path.Combine(install, "workspace");
    var diagnosticCache = Path.Combine(install, "downloads");
    Directory.CreateDirectory(Path.Combine(diagnosticData, "hermes-home", "hermes-agent", "venv", "Scripts"));
    File.WriteAllText(Path.Combine(install, "hermes.bat"), "@echo off\r\nset ROOT=%~dp0\r\ncall hermes-anywhere.paths.cmd\r\nset HERMES_DESKTOP_WEB_DIST=web-dist\r\npowershell -Command Start-Process");
    File.WriteAllText(Path.Combine(install, "Repair-Portable-Venv.ps1"), "# fixture");
    File.WriteAllText(Path.Combine(install, "Extract-Hermes-WebDist.ps1"), "# fixture");
    File.WriteAllText(Path.Combine(install, "hermes-anywhere.paths.cmd"), "set HERMES_ANYWHERE_DATA_ROOT=%ROOT%\\workspace");
    Directory.CreateDirectory(Path.Combine(install, "Hermes", "resources", "web-dist"));
    File.WriteAllText(Path.Combine(install, "Hermes", "resources", "web-dist", "index.html"), "fixture");
    File.WriteAllText(Path.Combine(diagnosticData, "hermes-home", "hermes-agent", "venv", "Scripts", "python.exe"), "fixture");
    File.WriteAllText(Path.Combine(diagnosticData, "hermes-home", "hermes-agent", "venv", "pyvenv.cfg"), $"home = {install}\\runtime\\python");
    var diagnosticReport = await new DiagnosticsService().RunAsync(new ManagerConfig
    {
        InstallRoot = install,
        DataRoot = diagnosticData,
        CacheRoot = diagnosticCache,
        RequirePortablePaths = false
    });
    Assert(diagnosticReport.IsHealthy, "healthy portable layout passes diagnostics");

    File.WriteAllText(Path.Combine(install, "hermes.bat"), "@echo off");
    diagnosticReport = await new DiagnosticsService().RunAsync(new ManagerConfig
    {
        InstallRoot = install,
        DataRoot = diagnosticData,
        CacheRoot = diagnosticCache,
        RequirePortablePaths = false
    });
    Assert(!diagnosticReport.IsHealthy, "launcher without relative-root integration fails diagnostics");
    var chinesePresentation = DiagnosticPresentationService.Build(diagnosticReport, "zh-CN");
    Assert(chinesePresentation.Summary == "需要处理", "Chinese diagnostics show a direct action-required conclusion");
    Assert(chinesePresentation.ReportText.Contains("建议："), "Chinese diagnostics include actionable suggestions");
    Assert(!chinesePresentation.ReportText.Contains("Action required", StringComparison.OrdinalIgnoreCase), "Chinese report does not leak an English conclusion");
    Assert(chinesePresentation.Rows.All(row => !string.IsNullOrWhiteSpace(row.Title)), "diagnostic result provides a readable title for every check");

    var setupRoot = Path.Combine(root, "first-run");
    Directory.CreateDirectory(Path.Combine(setupRoot, "Hermes"));
    File.WriteAllText(Path.Combine(setupRoot, "hermes.bat"), "@echo off");
    Assert(FirstRunSetupService.IsExistingBundle(setupRoot), "first run recognizes an existing portable bundle");
    Assert(!FirstRunSetupService.IsExistingBundle(Path.Combine(root, "missing")), "first run rejects an incomplete bundle");
    var firstRunConfig = new ManagerConfig();
    Assert(string.IsNullOrEmpty(firstRunConfig.ManifestUrl), "new installs do not claim a placeholder component channel");
    FirstRunSetupService.Configure(firstRunConfig, setupRoot);
    Assert(firstRunConfig.FirstRunCompleted, "first run completion is recorded");
    Assert(firstRunConfig.DataRoot == Path.Combine(setupRoot, "workspace"), "first run keeps data inside the portable bundle");
    Assert(firstRunConfig.CacheRoot == Path.Combine(setupRoot, "downloads"), "first run keeps downloads inside the portable bundle");

    if (args.Length == 2 && args[0] == "--verify-official")
    {
        await OfficialBootstrapService.VerifyPinnedInstallerAsync(args[1]);
        Console.WriteLine("PASS: pinned official installer hash and Authenticode signature");
    }

    Console.WriteLine("Hermes Anywhere installer self-test passed.");
}
finally
{
    try { Directory.Delete(root, true); } catch { }
}

static byte[] CreateZip(params (string Path, string Content)[] files)
{
    using var output = new MemoryStream();
    using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
        foreach (var file in files)
        {
            var entry = archive.CreateEntry(file.Path);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(file.Content);
        }
    return output.ToArray();
}

static void Assert(bool condition, string name)
{
    if (!condition) throw new Exception($"Self-test failed: {name}");
    Console.WriteLine($"PASS: {name}");
}

sealed class StaticHandler(byte[] content) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
}
