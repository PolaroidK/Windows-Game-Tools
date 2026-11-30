using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Anno117ModStudio;

public sealed class SetupWindow : Window
{
    private const string ProductName = "Anno 117 Mod Studio";
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    public SetupWindow()
    {
        Title = "Anno 117 Mod Studio installieren";
        Width = 620;
        Height = 430;
        MinWidth = 580;
        MinHeight = 390;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Style = (Style)Application.Current.FindResource(typeof(Window));

        var content = new StackPanel { Margin = new Thickness(28) };
        content.Children.Add(new TextBlock { Text = ProductName, FontSize = 26, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
        content.Children.Add(new TextBlock { Text = "Windows-Installation · Version 1.0", Foreground = new SolidColorBrush(Color.FromRgb(171, 190, 209)), Margin = new Thickness(0, 5, 0, 18) });
        content.Children.Add(new TextBlock { Text = "Die App wird fest in deinem Benutzerprofil installiert. Ein Startmenüeintrag und ein Eintrag unter Installierte Apps werden angelegt.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18) });
        content.Children.Add(new TextBlock { Text = "Installationsordner", Foreground = new SolidColorBrush(Color.FromRgb(171, 190, 209)), Margin = new Thickness(0, 0, 0, 5) });
        content.Children.Add(new TextBox { Text = InstallDirectory, IsReadOnly = true });
        content.Children.Add(new TextBlock { Text = "Es werden ein Startmenüeintrag und ein Eintrag unter Installierte Apps erstellt.", Foreground = new SolidColorBrush(Color.FromRgb(171, 190, 209)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 18) });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Abbrechen", IsCancel = true };
        var install = new Button { Content = "Installieren", IsDefault = true, Background = new SolidColorBrush(Color.FromRgb(199, 163, 94)), Foreground = Brushes.Black };
        install.Click += (_, _) => Install();
        buttons.Children.Add(cancel);
        buttons.Children.Add(install);
        content.Children.Add(buttons);
        content.Children.Add(status);
        Content = content;
    }

    private static string InstallDirectory => AppPaths.InstallDirectory;


    private void Install()
    {
        string target = InstallDirectory;
        string executable = Path.Combine(target, "Anno117ModStudio.exe");
        try
        {
            string? warning = InstallationService.Install(Environment.ProcessPath ?? throw new IOException("Die Setup-Datei fehlt."));
            status.Text = warning ?? "Installation abgeschlossen.";
            MessageBox.Show(this, warning ?? "Anno 117 Mod Studio wurde installiert.", ProductName, MessageBoxButton.OK, MessageBoxImage.Information);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(executable) { UseShellExecute = true });
            Close();
        }
        catch (Exception error)
        {
            status.Text = "Die Installation konnte nicht abgeschlossen werden.";
            MessageBox.Show(this, error.Message, "Installation fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

}
