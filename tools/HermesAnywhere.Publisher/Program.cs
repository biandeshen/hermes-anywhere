using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HermesAnywhere.Models;

var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
if (args.Length == 0) Fail("Usage: keygen <private.pem> <public.pem> | publish <spec.json> <private.pem> <output-dir> | verify <signed-manifest.json> <public.pem>");

if (args[0].Equals("keygen", StringComparison.OrdinalIgnoreCase))
{
    if (args.Length != 3) Fail("Usage: keygen <private.pem> <public.pem>");
    using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    WriteNewFile(args[1], key.ExportECPrivateKeyPem());
    WriteNewFile(args[2], key.ExportSubjectPublicKeyInfoPem());
    Console.WriteLine($"Created ECDSA P-256 key pair. Keep {args[1]} offline and private.");
    return;
}

if (args[0].Equals("verify", StringComparison.OrdinalIgnoreCase))
{
    if (args.Length != 3) Fail("Usage: verify <signed-manifest.json> <public.pem>");
    var envelope = JsonSerializer.Deserialize<SignedManifestEnvelope>(await File.ReadAllTextAsync(args[1]), jsonOptions)
                   ?? throw new InvalidDataException("Invalid signed manifest envelope.");
    var payload = Convert.FromBase64String(envelope.Payload);
    using var key = ECDsa.Create();
    key.ImportFromPem(await File.ReadAllTextAsync(args[2]));
    if (!key.VerifyData(payload, Convert.FromBase64String(envelope.Signature), HashAlgorithmName.SHA256))
        throw new InvalidDataException("Manifest signature verification failed.");
    var manifest = JsonSerializer.Deserialize<ReleaseManifest>(payload, jsonOptions)
                   ?? throw new InvalidDataException("Invalid manifest payload.");
    Console.WriteLine($"Verified release {manifest.ReleaseId} with {manifest.Components.Count} component(s).");
    return;
}

if (args[0].Equals("publish", StringComparison.OrdinalIgnoreCase))
{
    if (args.Length != 4) Fail("Usage: publish <spec.json> <private.pem> <output-dir>");
    var specPath = Path.GetFullPath(args[1]);
    var spec = JsonSerializer.Deserialize<PublisherSpec>(File.ReadAllText(specPath), jsonOptions) ?? throw new InvalidDataException("Invalid publisher spec.");
    if (!Uri.TryCreate(spec.BaseUrl, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps)
        throw new InvalidDataException("baseUrl must be an absolute HTTPS URL.");
    if (spec.Components.Count == 0) throw new InvalidDataException("Publisher spec contains no components.");

    var output = Path.GetFullPath(args[3]);
    Directory.CreateDirectory(output);
    var manifest = new ReleaseManifest { ReleaseId = spec.ReleaseId, Channel = spec.Channel };
    foreach (var item in spec.Components)
    {
        var source = Path.GetFullPath(item.SourcePath, Path.GetDirectoryName(specPath)!);
        if (!Directory.Exists(source)) throw new DirectoryNotFoundException(source);
        var fileName = $"{SafeName(item.Id)}-{SafeName(item.Version)}.zip";
        var archivePath = Path.Combine(output, fileName);
        if (File.Exists(archivePath)) File.Delete(archivePath);
        ZipFile.CreateFromDirectory(source, archivePath, CompressionLevel.SmallestSize, false);
        var bytes = await File.ReadAllBytesAsync(archivePath);
        manifest.Components.Add(new ReleaseComponent
        {
            Id = item.Id,
            Version = item.Version,
            Url = new Uri(baseUri, fileName).AbsoluteUri,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            Size = bytes.LongLength,
            Required = item.Required,
            TargetPath = item.TargetPath
        });
        Console.WriteLine($"Packed {item.Id}: {bytes.LongLength:N0} bytes");
    }

    var payload = JsonSerializer.SerializeToUtf8Bytes(manifest, jsonOptions);
    using var signingKey = ECDsa.Create();
    signingKey.ImportFromPem(await File.ReadAllTextAsync(args[2]));
    var publicKey = signingKey.ExportSubjectPublicKeyInfo();
    var envelope = new SignedManifestEnvelope
    {
        KeyId = Convert.ToHexString(SHA256.HashData(publicKey))[..16].ToLowerInvariant(),
        Payload = Convert.ToBase64String(payload),
        Signature = Convert.ToBase64String(signingKey.SignData(payload, HashAlgorithmName.SHA256))
    };
    await File.WriteAllTextAsync(Path.Combine(output, "manifest.signed.json"), JsonSerializer.Serialize(envelope, jsonOptions));
    await File.WriteAllTextAsync(Path.Combine(output, "trusted-manifest-key.pem"), signingKey.ExportSubjectPublicKeyInfoPem());
    Console.WriteLine($"Signed release {spec.ReleaseId} with key {envelope.KeyId}.");
    return;
}

Fail($"Unknown command '{args[0]}'.");

static void WriteNewFile(string path, string content)
{
    path = Path.GetFullPath(path);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    using var writer = new StreamWriter(stream);
    writer.Write(content);
}

static string SafeName(string value) => string.Concat(value.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
static void Fail(string message) { Console.Error.WriteLine(message); Environment.Exit(2); }

sealed class PublisherSpec
{
    public string ReleaseId { get; set; } = "";
    public string Channel { get; set; } = "stable";
    public string BaseUrl { get; set; } = "";
    public List<PublisherComponent> Components { get; set; } = [];
}

sealed class PublisherComponent
{
    public string Id { get; set; } = "";
    public string Version { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public string TargetPath { get; set; } = ".";
    public bool Required { get; set; } = true;
}
