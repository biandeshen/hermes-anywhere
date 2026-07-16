using System.Windows;
using System.Reflection;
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
    private bool _languageReady;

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
            LocalizationService.Apply(_config.Language);
            PopulateConfig();
            SelectLanguage();
            _languageReady = true;
            SetManagerVersion();
            await RunFirstSetupAsync();
            await RefreshAsync();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void SetManagerVersion()
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown";
        ManagerVersionText.Text = $"v{version} · {LocalizationService.Text("ManagerChannel")}";
    }

    private async Task RunFirstSetupAsync()
    {
        if (_config.FirstRunCompleted) return;

        var welcome = new FirstRunWindow { Owner = this };
        welcome.ShowDialog();
        if (welcome.Choice == FirstRunChoice.Later) return;

        var dialog = new OpenFolderDialog
        {
            Title = LocalizationService.Text(welcome.Choice == FirstRunChoice.Existing
                ? "SelectExistingFolder"
                : "SelectNewFolder"),
            InitialDirectory = Directory.Exists(_config.InstallRoot) ? _config.InstallRoot : null
        };
        if (dialog.ShowDialog(this) != true) return;

        if (welcome.Choice == FirstRunChoice.Existing && !FirstRunSetupService.IsExistingBundle(dialog.FolderName))
        {
            MessageBox.Show(LocalizationService.Text("InvalidBundle"), "Hermes Anywhere",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        FirstRunSetupService.Configure(_config, dialog.FolderName);
        _configService.Save(_config);
        PopulateConfig();
        await Task.CompletedTask;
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

    private void SelectLanguage()
    {
        var selected = LocalizationService.Normalize(_config.Language);
        LanguageBox.SelectedItem = LanguageBox.Items.OfType<System.Windows.Controls.ComboBoxItem>()
            .First(item => string.Equals(item.Tag as string, selected, StringComparison.OrdinalIgnoreCase));
    }

    private async Task RefreshAsync()
    {
        StatusPill.Text = LocalizationService.Text("StatusInspecting");
        InstallationSummaryText.Text = LocalizationService.Text("CheckingInstallation");
        InstallationSummaryText.Foreground = Brush("#C2C2CA");
        SetActivity("ActivityChecking", "RefreshHint", "#C2C2CA");
        var status = await _installationService.InspectAsync(InstallRootBox.Text);
        InstallPathText.Text = status.Root;
        DesktopVersionText.Text = status.DesktopVersion;
        AgentVersionText.Text = status.AgentVersion;
        PythonVersionText.Text = status.PythonVersion;
        StatusPill.Text = LocalizationService.Text(status.IsInstalled ? "StatusReady" : "StatusNotInstalled");
        InstallationSummaryText.Text = LocalizationService.Text(status.IsInstalled ? "InstallationReady" : "InstallationIncomplete");
        InstallationSummaryText.Foreground = Brush(status.IsInstalled ? "#35D0A0" : "#FFCB6B");
        LaunchButton.IsEnabled = status.IsInstalled;
        DriveWarning.Visibility = status.UsesSystemDrive && PortableOnlyCheck.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        FooterText.Text = LocalizationService.Text(status.IsInstalled ? "InstalledFooter" : "NotInstalledFooter");
        ActivityTitleText.Text = LocalizationService.Text(status.IsInstalled ? "ActivityInstalled" : "ActivityNotInstalled");
        ActivityTitleText.Foreground = Brush(status.IsInstalled ? "#35D0A0" : "#FFCB6B");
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

    private async void Language_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!_languageReady || LanguageBox.SelectedItem is not System.Windows.Controls.ComboBoxItem item) return;
        try
        {
            _config.Language = item.Tag as string ?? "auto";
            LocalizationService.Apply(_config.Language);
            _configService.Save(_config);
            SetManagerVersion();
            await RefreshAsync();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private async void Save_Click(object sender, RoutedEventArgs e) { try { SaveConfig(); await RefreshAsync(); SetActivity("ActivitySaved", "ActivitySavedDetail", "#35D0A0"); } catch (Exception ex) { ShowError(ex); } }
    private async void Refresh_Click(object sender, RoutedEventArgs e) { try { await RefreshAsync(); } catch (Exception ex) { ShowError(ex); } }
    private void Launch_Click(object sender, RoutedEventArgs e) => Run(() => { _installationService.Launch(InstallRootBox.Text); SetActivity("ActivityLaunched", "ActivityLaunchedDetail", "#35D0A0"); });
    private void Repair_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm("ConfirmRepair")) return;
        Run(() => { _installationService.Repair(InstallRootBox.Text); SetActivity("ActivityExternal", "ActivityRepairDetail", "#FFCB6B"); });
    }
    private void Update_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirm("ConfirmUpdate")) return;
        Run(() => { _installationService.Update(InstallRootBox.Text); SetActivity("ActivityExternal", "ActivityUpdateDetail", "#FFCB6B"); });
    }
    private void OpenInstall_Click(object sender, RoutedEventArgs e) => Run(() => { _installationService.OpenFolder(InstallRootBox.Text); SetActivity("ActivityFolderOpened", "ActivityFolderDetail", "#C2C2CA"); });
    private void OpenData_Click(object sender, RoutedEventArgs e) => Run(() => { _installationService.OpenFolder(DataRootBox.Text); SetActivity("ActivityFolderOpened", "ActivityFolderDetail", "#C2C2CA"); });

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SaveConfig();
            if (string.IsNullOrWhiteSpace(_config.ManifestUrl))
                throw new InvalidDataException("No production component channel is configured yet. Enter a trusted HTTPS manifest URL in Advanced settings.");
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
            StatusPill.Text = LocalizationService.Text("StatusDiagnosing");
            var report = await _diagnosticsService.RunAsync(_config);
            var presentation = DiagnosticPresentationService.Build(report, _config.Language);
            var reportPath = Path.Combine(_config.CacheRoot, "diagnostics", $"portability-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            await File.WriteAllTextAsync(reportPath, presentation.ReportText);
            StatusPill.Text = LocalizationService.Text(report.IsHealthy ? "StatusReady" : "StatusAttention");
            SetActivity("ActivityDiagnosticComplete", report.IsHealthy ? "ActivityDiagnosticReady" : "ActivityDiagnosticFailed",
                report.IsHealthy ? "#35D0A0" : "#FF7B72");
            new DiagnosticResultWindow(presentation, reportPath) { Owner = this }.ShowDialog();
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

    private static System.Windows.Media.Brush Brush(string color) =>
        (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(color)!;

    private void SetActivity(string titleKey, string detailKey, string color)
    {
        ActivityTitleText.Text = LocalizationService.Text(titleKey);
        ActivityTitleText.Foreground = Brush(color);
        FooterText.Text = LocalizationService.Text(detailKey);
    }

    private static bool Confirm(string messageKey) => MessageBox.Show(
        LocalizationService.Text(messageKey), LocalizationService.Text("ConfirmActionTitle"),
        MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    private static void ShowError(Exception ex) => MessageBox.Show(ex.Message, "Hermes Anywhere", MessageBoxButton.OK, MessageBoxImage.Error);
}
