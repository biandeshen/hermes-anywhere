using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed class PackageInstallerService(HttpClient httpClient)
{
    public async Task InstallAsync(
        ReleaseManifest manifest,
        string installRoot,
        string cacheRoot,
        bool keepDownloads,
        IProgress<InstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ValidateManifest(manifest);
        installRoot = Path.GetFullPath(installRoot);
        cacheRoot = Path.GetFullPath(cacheRoot);
        Directory.CreateDirectory(installRoot);
        Directory.CreateDirectory(cacheRoot);

        var operationId = $"install-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}";
        var workRoot = Path.Combine(cacheRoot, ".hermes-anywhere", operationId);
        var downloadRoot = Path.Combine(workRoot, "downloads");
        var stagingRoot = Path.Combine(workRoot, "staging");
        var backupRoot = Path.Combine(workRoot, "backup");
        Directory.CreateDirectory(downloadRoot);
        Directory.CreateDirectory(stagingRoot);

        try
        {
            var components = manifest.Components.Where(component => component.Required).ToList();
            for (var index = 0; index < components.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var component = components[index];
                var archive = Path.Combine(downloadRoot, SafeFileName(component.Id) + ".zip");
                var basePercent = index * 65d / components.Count;
                await DownloadAsync(component, archive, basePercent, 65d / components.Count, progress, cancellationToken);

                progress?.Report(new("Extracting", component.Id, basePercent + 60d / components.Count));
                var componentStage = SafeChildPath(stagingRoot, component.Id);
                Directory.CreateDirectory(componentStage);
                ZipFile.ExtractToDirectory(archive, componentStage, true);
            }

            progress?.Report(new("Installing", "Applying verified components", 70));
            ApplyTransaction(manifest, stagingRoot, installRoot, backupRoot, progress, cancellationToken);
            progress?.Report(new("Complete", $"Installed {manifest.ReleaseId}", 100));

            if (keepDownloads)
            {
                var retained = Path.Combine(cacheRoot, "packages", string.IsNullOrWhiteSpace(manifest.ReleaseId) ? operationId : SafeFileName(manifest.ReleaseId));
                Directory.CreateDirectory(Path.GetDirectoryName(retained)!);
                if (Directory.Exists(retained)) Directory.Delete(retained, true);
                Directory.Move(downloadRoot, retained);
            }
        }
        finally
        {
            TryDeleteDirectory(workRoot);
        }
    }

    private async Task DownloadAsync(ReleaseComponent component, string destination, double start, double span,
        IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var uri = new Uri(component.Url, UriKind.Absolute);
        if (uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback)
            throw new InvalidDataException($"Component '{component.Id}' must use HTTPS.");

        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var expectedLength = component.Size > 0 ? component.Size : response.Content.Headers.ContentLength ?? 0;
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var target = new FileStream(destination + ".part", FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 128, true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[1024 * 128];
        long received = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            hash.AppendData(buffer, 0, read);
            received += read;
            var ratio = expectedLength > 0 ? Math.Min(1d, received / (double)expectedLength) : 0d;
            progress?.Report(new("Downloading", $"{component.Id} ({FormatBytes(received)})", start + ratio * span));
        }
        await target.FlushAsync(cancellationToken);
        await target.DisposeAsync();

        if (component.Size > 0 && received != component.Size)
            throw new InvalidDataException($"Component '{component.Id}' size mismatch. Expected {component.Size}, received {received}.");
        var actualHash = Convert.ToHexString(hash.GetHashAndReset());
        if (!actualHash.Equals(component.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Component '{component.Id}' SHA-256 verification failed.");
        File.Move(destination + ".part", destination, true);
    }

    private static void ApplyTransaction(ReleaseManifest manifest, string stagingRoot, string installRoot, string backupRoot,
        IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var createdFiles = new List<string>();
        var backedUpFiles = new List<(string Destination, string Backup)>();
        try
        {
            var files = manifest.Components.Where(c => c.Required).SelectMany(component =>
            {
                var sourceRoot = SafeChildPath(stagingRoot, component.Id);
                var targetRoot = SafeChildPath(installRoot, component.TargetPath);
                return Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories)
                    .Select(source => (Source: source, Destination: SafeChildPath(targetRoot, Path.GetRelativePath(sourceRoot, source))));
            }).ToList();

            for (var index = 0; index < files.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var file = files[index];
                Directory.CreateDirectory(Path.GetDirectoryName(file.Destination)!);
                if (File.Exists(file.Destination))
                {
                    var backup = SafeChildPath(backupRoot, Path.GetRelativePath(installRoot, file.Destination));
                    Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                    File.Copy(file.Destination, backup, true);
                    backedUpFiles.Add((file.Destination, backup));
                }
                else createdFiles.Add(file.Destination);

                var temporary = file.Destination + ".hermes-new";
                File.Copy(file.Source, temporary, true);
                File.Move(temporary, file.Destination, true);
                progress?.Report(new("Installing", Path.GetFileName(file.Destination), 70 + 29d * (index + 1) / Math.Max(1, files.Count)));
            }
        }
        catch
        {
            foreach (var file in createdFiles.AsEnumerable().Reverse()) TryDeleteFile(file);
            foreach (var item in backedUpFiles.AsEnumerable().Reverse())
            {
                Directory.CreateDirectory(Path.GetDirectoryName(item.Destination)!);
                File.Copy(item.Backup, item.Destination, true);
            }
            throw;
        }
    }

    private static void ValidateManifest(ReleaseManifest manifest)
    {
        if (manifest.SchemaVersion != 1) throw new InvalidDataException($"Unsupported manifest schema {manifest.SchemaVersion}.");
        if (manifest.Components.Count == 0) throw new InvalidDataException("The manifest contains no components.");
        foreach (var component in manifest.Components.Where(c => c.Required))
        {
            if (string.IsNullOrWhiteSpace(component.Id) || string.IsNullOrWhiteSpace(component.Url))
                throw new InvalidDataException("Every required component needs an id and URL.");
            if (component.ArchiveType != "zip") throw new InvalidDataException($"Unsupported archive type '{component.ArchiveType}'.");
            if (component.Sha256.Length != 64 || !component.Sha256.All(Uri.IsHexDigit))
                throw new InvalidDataException($"Component '{component.Id}' has an invalid SHA-256 value.");
        }
    }

    private static string SafeChildPath(string root, string relative)
    {
        root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var result = Path.GetFullPath(relative, root);
        if (!result.StartsWith(root, StringComparison.OrdinalIgnoreCase) && !string.Equals(result.TrimEnd(Path.DirectorySeparatorChar), root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Path escapes its portable root: {relative}");
        return result;
    }

    private static string SafeFileName(string value) => string.Concat(value.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
    private static string FormatBytes(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / 1024d / 1024d:F1} MiB" : $"{bytes / 1024d:F1} KiB";
    private static void TryDeleteFile(string path) { try { File.Delete(path); } catch { } }
    private static void TryDeleteDirectory(string path) { try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { } }
}
