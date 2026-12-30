using System.Windows;

namespace CompressedFileViewer.Windows;
/// <summary>
/// Interaktionslogik für CompressDialog.xaml
/// </summary>
public partial class DecompressDialog : DialogWindow
{
    public DecompressDialog() => InitializeComponent();


    private void Cancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private Settings.CompressionSettings[]? compressionSettings;
    public Settings.CompressionSettings[]? CompressionSettings
    {
        get => compressionSettings;
        set
        {
            compressionSettings = value;
            lstAlg.Items.Clear();
            if (compressionSettings == null) return;
            foreach (Settings.CompressionSettings item in compressionSettings)
                _ = lstAlg.Items.Add(item.AlgorithmName);
        }
    }

    public Settings.CompressionSettings? SelectedCompression => lstAlg.SelectedIndex == -1 ? null : compressionSettings![lstAlg.SelectedIndex];



    private void Compress(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void ListDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Only if an entry was clicked, not the empty space or the scroll bar
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && System.Windows.Controls.ItemsControl.ContainerFromElement(lstAlg, (DependencyObject)e.OriginalSource) != null)
            Compress(sender, e);
    }
}
