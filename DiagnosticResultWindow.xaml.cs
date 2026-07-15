using System.Diagnostics;
using System.Windows;
using HermesAnywhere.Services;

namespace HermesAnywhere;

public partial class DiagnosticResultWindow : Window
{
    private readonly string _reportText;
    private readonly string _reportPath;

    public DiagnosticResultWindow(DiagnosticPresentation presentation, string reportPath)
    {
        InitializeComponent();
        DataContext = presentation;
        _reportText = presentation.ReportText;
        _reportPath = reportPath;
    }

    private void Copy_Click(object sender, RoutedEventArgs e) => Clipboard.SetText(_reportText);
    private void OpenFolder_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_reportPath}\"") { UseShellExecute = true });
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
