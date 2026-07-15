using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using HermesAnywhere.Models;

namespace HermesAnywhere.Services;

public sealed class OfficialBootstrapService(HttpClient httpClient)
{
    public const string DownloadUrl = "https://hermes-assets.nousresearch.com/Hermes-Setup.exe?build=1f41bdbecda2";
    public const string ExpectedSha256 = "505DFB4C2C1052B055E3FC694A76CB7CE093A64962C7713AA294F5549C6734F5";
    public const string ExpectedPublisher = "Nous Research Inc.";

    public async Task<string> DownloadAndVerifyAsync(string cacheRoot, IProgress<InstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(Path.GetFullPath(cacheRoot), "official-bootstrap");
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, "Hermes-Setup.exe");
        var temporary = destination + ".part";

        progress?.Report(new("Downloading", "Official Nous Research installer", 5));
        using var response = await httpClient.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (var target = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 128, true))
        {
            var total = response.Content.Headers.ContentLength ?? 0;
            var buffer = new byte[1024 * 128];
            long received = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                received += read;
                progress?.Report(new("Downloading", $"Official installer ({received / 1024d / 1024d:F1} MiB)", total > 0 ? 5 + 65d * received / total : 35));
            }
        }

        progress?.Report(new("Verifying", "Windows Authenticode signature", 80));
        try { await VerifyPinnedInstallerAsync(temporary, cancellationToken); }
        catch { File.Delete(temporary); throw; }
        File.Move(temporary, destination, true);
        progress?.Report(new("Verified", "Signed by Nous Research Inc.", 100));
        return destination;
    }

    public static async Task VerifyPinnedInstallerAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
        if (!actualHash.Equals(ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Official installer SHA-256 does not match the pinned release.");
        AuthenticodeVerifier.Verify(path, ExpectedPublisher);
    }

    public Process Launch(string installer, ManagerConfig config)
    {
        Directory.CreateDirectory(config.InstallRoot);
        Directory.CreateDirectory(config.DataRoot);
        Directory.CreateDirectory(config.CacheRoot);
        var start = new ProcessStartInfo(installer)
        {
            WorkingDirectory = config.InstallRoot,
            UseShellExecute = false
        };
        start.Environment["HERMES_HOME"] = Path.Combine(config.DataRoot, "hermes-home");
        start.Environment["HERMES_DESKTOP_USER_DATA_DIR"] = Path.Combine(config.DataRoot, "userData");
        start.Environment["UV_CACHE_DIR"] = Path.Combine(config.CacheRoot, "uv");
        return Process.Start(start) ?? throw new InvalidOperationException("The official installer did not start.");
    }
}

internal static class AuthenticodeVerifier
{
    private static readonly Guid VerifyAction = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    public static void Verify(string path, string expectedPublisher)
    {
        var fileInfo = new WinTrustFileInfo(path);
        var fileInfoPointer = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustFileInfo>());
        try
        {
            Marshal.StructureToPtr(fileInfo, fileInfoPointer, false);
            var data = new WinTrustData(fileInfoPointer);
            var action = VerifyAction;
            var result = WinVerifyTrust(new IntPtr(-1), ref action, ref data);
            if (result != 0) throw new InvalidDataException($"Windows rejected the installer signature (0x{result:X8}).");

            using var certificate = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
            if (!certificate.Subject.Contains($"O={expectedPublisher}", StringComparison.OrdinalIgnoreCase) &&
                !certificate.Subject.Contains($"CN={expectedPublisher}", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Unexpected installer publisher: {certificate.Subject}");
        }
        finally { Marshal.FreeHGlobal(fileInfoPointer); }
    }

    [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int WinVerifyTrust(IntPtr hwnd, [In] ref Guid actionId, [In] ref WinTrustData data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustFileInfo
    {
        public uint StructSize;
        [MarshalAs(UnmanagedType.LPWStr)] public string FilePath;
        public IntPtr FileHandle;
        public IntPtr KnownSubject;
        public WinTrustFileInfo(string path) { StructSize = (uint)Marshal.SizeOf<WinTrustFileInfo>(); FilePath = path; FileHandle = IntPtr.Zero; KnownSubject = IntPtr.Zero; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WinTrustData
    {
        public uint StructSize;
        public IntPtr PolicyCallbackData;
        public IntPtr SipClientData;
        public uint UIChoice;
        public uint RevocationChecks;
        public uint UnionChoice;
        public IntPtr FileInfo;
        public uint StateAction;
        public IntPtr StateData;
        public IntPtr UrlReference;
        public uint ProviderFlags;
        public uint UIContext;
        public WinTrustData(IntPtr fileInfo) { StructSize = (uint)Marshal.SizeOf<WinTrustData>(); PolicyCallbackData = IntPtr.Zero; SipClientData = IntPtr.Zero; UIChoice = 2; RevocationChecks = 0; UnionChoice = 1; FileInfo = fileInfo; StateAction = 0; StateData = IntPtr.Zero; UrlReference = IntPtr.Zero; ProviderFlags = 0; UIContext = 0; }
    }
}
