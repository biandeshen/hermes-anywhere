using System.Collections.Concurrent;
using System.IO.Compression;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: SafeZipExtract <archive.zip> <destination>");
    return 2;
}

var archivePath = Path.GetFullPath(args[0]);
var destination = Path.GetFullPath(args[1]).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
Directory.CreateDirectory(destination);

using var indexArchive = ZipFile.OpenRead(archivePath);
var entryNames = indexArchive.Entries.Where(entry => !string.IsNullOrEmpty(entry.Name)).Select(entry => entry.FullName).ToList();
var errors = new ConcurrentQueue<Exception>();
const int workers = 8;
await Parallel.ForEachAsync(Enumerable.Range(0, workers), new ParallelOptions { MaxDegreeOfParallelism = workers }, async (worker, token) =>
{
    using var workerArchive = ZipFile.OpenRead(archivePath);
    var workerEntries = workerArchive.Entries.Where(entry => !string.IsNullOrEmpty(entry.Name)).ToList();
    for (var index = worker; index < workerEntries.Count; index += workers)
    {
        var entry = workerEntries[index];
        try
        {
            var target = Path.GetFullPath(entry.FullName.Replace('/', Path.DirectorySeparatorChar), destination);
            if (!target.StartsWith(destination, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"ZIP entry escapes destination: {entry.FullName}");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await using var input = entry.Open();
            await using var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 128, true);
            await input.CopyToAsync(output, token);
        }
        catch (Exception ex) { errors.Enqueue(new IOException($"Failed to extract {entry.FullName}", ex)); }
    }
});

if (errors.TryPeek(out var error)) throw new AggregateException($"Extraction failed with {errors.Count} error(s).", error);
Console.WriteLine($"Extracted {entryNames.Count:N0} files to {destination}");
return 0;
