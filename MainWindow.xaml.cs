using System.Windows;
using HermesAnywhere.Models;
using HermesAnywhere.Services;
using Microsoft.Win32;

namespace HermesAnywhere;

public partial class MainWindow : Window
{
    private readonly ConfigService _configService = new();
    private readonly InstallationService _installationService = new();
    private ManagerConfig _config = new();

    public MainWindow()
    {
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
        _configService.Save(_config);
    }

    private async void Save_Click(object sender, RoutedEventArgs e) { try { SaveConfig(); await RefreshAsync(); } catch (Exception ex) { ShowError(ex); } }
    private async void Refresh_Click(object sender, RoutedEventArgs e) { try { await RefreshAsync(); } catch (Exception ex) { ShowError(ex); } }
    private void Launch_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.Launch(InstallRootBox.Text));
    private void Repair_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.Repair(InstallRootBox.Text));
    private void Update_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.Update(InstallRootBox.Text));
    private void OpenInstall_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.OpenFolder(InstallRootBox.Text));
    private void OpenData_Click(object sender, RoutedEventArgs e) => Run(() => _installationService.OpenFolder(DataRootBox.Text));

    private void Install_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("The manifest client and storage policy are ready. Signed component download and SHA-256 installation are the next implementation milestone.", "Hermes Anywhere", MessageBoxButton.OK, MessageBoxImage.Information);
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

