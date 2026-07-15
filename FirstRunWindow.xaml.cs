using System.Windows;

namespace HermesAnywhere;

public partial class FirstRunWindow : Window
{
    public FirstRunChoice Choice { get; private set; }

    public FirstRunWindow() => InitializeComponent();

    private void Existing_Click(object sender, RoutedEventArgs e) { Choice = FirstRunChoice.Existing; DialogResult = true; }
    private void New_Click(object sender, RoutedEventArgs e) { Choice = FirstRunChoice.New; DialogResult = true; }
    private void Later_Click(object sender, RoutedEventArgs e) { Choice = FirstRunChoice.Later; DialogResult = false; }
}

public enum FirstRunChoice { Later, Existing, New }
