using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed class ManifestService(HttpClient httpClient)
{
    public async Task<ReleaseManifest> FetchAsync(string url, string trustedPublicKeyPath, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var envelope = JsonSerializer.Deserialize<SignedManifestEnvelope>(json, JsonOptions)
                       ?? throw new InvalidDataException("The signed manifest envelope is empty or invalid.");
        if (envelope.SchemaVersion != 1 || envelope.Algorithm != "ECDSA-P256-SHA256")
            throw new InvalidDataException("The manifest uses an unsupported signature format.");
        byte[] payload;
        byte[] signature;
        try
        {
            payload = Convert.FromBase64String(envelope.Payload);
            signature = Convert.FromBase64String(envelope.Signature);
        }
        catch (FormatException ex) { throw new InvalidDataException("The signed manifest contains invalid Base64 data.", ex); }

        using var key = ECDsa.Create();
        key.ImportFromPem(await LoadTrustedKeyAsync(trustedPublicKeyPath, cancellationToken));
        if (!key.VerifyData(payload, signature, HashAlgorithmName.SHA256))
            throw new InvalidDataException("Manifest signature verification failed. No components were downloaded.");

        return JsonSerializer.Deserialize<ReleaseManifest>(payload, JsonOptions)
               ?? throw new InvalidDataException("The verified manifest payload is invalid.");
    }

    private static async Task<string> LoadTrustedKeyAsync(string path, CancellationToken cancellationToken)
    {
        if (File.Exists(path)) return await File.ReadAllTextAsync(path, cancellationToken);
        await using var stream = typeof(ManifestService).Assembly.GetManifestResourceStream("HermesAnywhere.TrustedManifestKey.pem")
                                 ?? throw new InvalidDataException("The embedded manifest trust key is missing.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
}
