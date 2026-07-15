using System.Windows;
using HermesAnywhere.Models;
using HermesAnywhere.Services;
using Microsoft.Win32;

namespace HermesAnywhere;

public partial class MainWindow : Window
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromMinutes(30) };
    private readonly ConfigService _configService = new();
    private readonly InstallationService _installationService = new();
    private readonly ManifestService _manifestService;
    private readonly PackageInstallerService _packageInstallerService;
    private readonly OfficialBootstrapService _officialBootstrapService;
    private readonly DiagnosticsService _diagnosticsService = new();
    private ManagerConfig _config = new();

    public MainWindow()
    {
        _manifestService = new ManifestService(_httpClient);
        _packageInstallerService = new PackageInstallerService(_httpClient);
        _officialBootstrapService = new OfficialBootstrapService(_httpClient);
        InitializeComponent();
        Loaded += async (_, _) => await InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            _config = _configService.Load();
            PopulateConfig();
            await RefreshAsync();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void PopulateConfig()
    {
        InstallRootBox.Text = _config.InstallRoot;
        DataRootBox.Text = _config.DataRoot;
        CacheRootBox.Text = _config.CacheRoot;
        PortableOnlyCheck.IsChecked = _config.RequirePortablePaths;
        KeepDownloadsCheck.IsChecked = _config.KeepDownloadedPackages;
        ManifestUrlBox.Text = _config.ManifestUrl;
    }

    private async Task RefreshAsync()
    {
        StatusPill.Text = "Inspecting…";
        var status = await _installationService.InspectAsync(InstallRootBox.Text);
        InstallPathText.Text = status.Root;
        DesktopVersionText.Text = status.DesktopVersion;
        AgentVersionText.Text = status.AgentVersion;
        PythonVersionText.Text = status.PythonVersion;
        StatusPill.Text = status.IsInstalled ? "Ready" : "Not installed";
        LaunchButton.IsEnabled = status.IsInstalled;
        DriveWarning.Visibility = status.UsesSystemDrive && PortableOnlyCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        FooterText.Text = status.IsInstalled ? "Existing portable Hermes detected and ready to manage." : "Choose a location, then install from a signed component manifest.";
    }

    private void SaveConfig()
    {
        _config.InstallRoot = Path.GetFullPath(InstallRootBox.Text);
        _config.DataRoot = Path.GetFullPath(DataRootBox.Text);
        _config.CacheRoot = Path.GetFullPath(CacheRootBox.Text);
        _config.RequirePortablePaths = PortableOnlyCheck.IsChecked == true;
        _config.KeepDownloadedPackages = KeepDownloadsCheck.IsChecked == true;
        _config.ManifestUrl = ManifestUrlBox.Text.Trim();
        _configService.Save(_config);
        _configService.WriteBundlePathConfig(_config);
    }

    private async void Save_Click(object sender, RoutedEventArgs e) { try { SaveConfig(); await RefreshAsync(); } catch (Exception ex) { ShowError(ex); } }
    private async void Refresh_Click(object sender, RoutedEventArgs e) { try { await RefreshAsync(); } catch (Exception ex) { ShowError(ex); } }
    private void Launch_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.Launch(InstallRootBox.Text));
    private void Repair_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.Repair(InstallRootBox.Text));
    private void Update_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.Update(InstallRootBox.Text));
    private void OpenInstall_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.OpenFolder(InstallRootBox.Text));
    private void OpenData_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.OpenFolder(DataRootBox.Text));

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SaveConfig();
            if (!Uri.TryCreate(_config.ManifestUrl, UriKind.Absolute, out var manifestUri) ||
                (manifestUri.Scheme != Uri.UriSchemeHttps && !manifestUri.IsLoopback))
                throw new InvalidDataException("Manifest URL must use HTTPS (localhost is allowed for testing).");

            InstallButton.IsEnabled = false;
            InstallProgressBar.Visibility = Visibility.Visible;
            InstallProgressText.Visibility = Visibility.Visible;
            var progress = new Progress<InstallProgress>(item =>
            {
                InstallProgressBar.Value = item.Percent;
                InstallProgressText.Text = $"{item.Stage}: {item.Detail}";
            });
            InstallProgressText.Text = "Fetching component manifest...";
            var manifest = await _manifestService.FetchAsync(_config.ManifestUrl, _config.TrustedManifestKeyPath);
            await _packageInstallerService.InstallAsync(manifest, _config.InstallRoot, _config.CacheRoot,
                _config.KeepDownloadedPackages, progress);
            _configService.WriteBundlePathConfig(_config);
            await RefreshAsync();
            MessageBox.Show("Hermes components were verified and installed successfully.", "Hermes Anywhere", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { ShowError(ex); }
        finally { InstallButton.IsEnabled = true; }
    }

    private async void OfficialInstall_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SaveConfig();
            var consent = MessageBox.Show(
                "Hermes Anywhere will download the pinned installer from hermes-assets.nousresearch.com, verify its SHA-256 and Windows signature, then open the official Nous Research installer. Continue?",
                "Official Hermes installer", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (consent != MessageBoxResult.Yes) return;

            OfficialInstallButton.IsEnabled = false;
            InstallProgressBar.Visibility = Visibility.Visible;
            InstallProgressText.Visibility = Visibility.Visible;
            var progress = new Progress<InstallProgress>(item =>
            {
                InstallProgressBar.Value = item.Percent;
                InstallProgressText.Text = $"{item.Stage}: {item.Detail}";
            });
            var installer = await _officialBootstrapService.DownloadAndVerifyAsync(_config.CacheRoot, progress);
            _officialBootstrapService.Launch(installer, _config);
            InstallProgressText.Text = "Official Nous Research installer opened.";
        }
        catch (Exception ex) { ShowError(ex); }
        finally { OfficialInstallButton.IsEnabled = true; }
    }

    private async void Diagnostics_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SaveConfig();
            StatusPill.Text = "Diagnosing...";
            var report = await _diagnosticsService.RunAsync(_config);
            var reportPath = Path.Combine(_config.CacheRoot, "diagnostics", $"portability-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            await File.WriteAllTextAsync(reportPath, report.ToString());
            Clipboard.SetText(report.ToString());
            StatusPill.Text = report.IsHealthy ? "Ready" : "Needs attention";
            MessageBox.Show($"{report}\n\nThe report was copied to the clipboard and saved to:\n{reportPath}",
                "Portability diagnostics", MessageBoxButton.OK,
                report.IsHealthy ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void BrowseInstall_Click(object sender, RoutedEventArgs e) => BrowseInto(InstallRootBox);
    private void BrowseData_Click(object sender, RoutedEventArgs e) => BrowseInto(DataRootBox);
    private void BrowseCache_Click(object sender, RoutedEventArgs e) => BrowseInto(CacheRootBox);

    private static void BrowseInto(System.Windows.Controls.TextBox target)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = Directory.Exists(target.Text) ? target.Text : null };
        if (dialog.ShowDialog() == true) target.Text = dialog.FolderName;
    }

    private static void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) { ShowError(ex); }
    }

    private static void ShowError(Exception ex) => MessageBox.Show(ex.Message, "Hermes Anywhere", MessageBoxButton.OK, MessageBoxImage.Error);
}
