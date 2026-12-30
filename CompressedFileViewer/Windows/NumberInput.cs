using System.Windows;
using System.Windows.Controls;

namespace CompressedFileViewer.Windows;
internal static class NumberInput
{
    /// <summary>
    /// Reads a number from a text box and shows a message if it is invalid.
    /// </summary>
    public static bool TryRead(TextBox textBox, string name, int min, int max, out int value)
    {
        if (int.TryParse(textBox.Text, out value) && value >= min && value <= max)
            return true;
        _ = MessageBox.Show($"{name} must be a number from {min} to {max}.", Plugin.PluginName, MessageBoxButton.OK, MessageBoxImage.Warning);
        _ = textBox.Focus();
        return false;
    }
}
