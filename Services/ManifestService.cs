using System.Net.Http;
using System.Text.Json;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed class ManifestService(HttpClient httpClient)
{
    public async Task<ReleaseManifest> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<ReleaseManifest>(stream, cancellationToken: cancellationToken)
               ?? throw new InvalidDataException("The release manifest is empty or invalid.");
    }
}

