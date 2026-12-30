using CompressedFileViewer.PluginInfrastructure;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;

namespace CompressedFileViewer.Windows;

/// <summary>
/// Base class of all windows. Applies Theme.xaml with colors that match the light or dark mode of Notepad++.
/// </summary>
public partial class DialogWindow : Window
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const string Component = "/CompressedFileViewer.plugin;component/";

    private readonly bool isDark;

    public DialogWindow()
    {
        Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(new Uri(Component + "Windows/Theme.xaml", UriKind.Relative)));
        isDark = SetColors();

        SetResourceReference(BackgroundProperty, "WindowBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        UseLayoutRounding = true;
        ShowInTaskbar = false;
        Icon = new BitmapImage(new Uri("pack://application:,,," + Component + "icons/gzip-filled.png"));

        // Keep the window in front of Notepad++ and center it there
        nint owner = PluginBase.nppData._nppHandle;
        if (owner != 0)
            _ = new WindowInteropHelper(this) { Owner = owner };
        WindowStartupLocation = owner != 0 ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;

        AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler(OpenLink));
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (isDark)
        {
            int enabled = 1;
            // Older Windows versions return an error and keep the light title bar
            _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref enabled, sizeof(int));
        }
    }

    /// <summary>
    /// Creates the brushes used in Theme.xaml.
    /// </summary>
    /// <returns>True if the colors are dark.</returns>
    private bool SetColors()
    {
        if (SystemParameters.HighContrast)
        {
            Set("WindowBrush", SystemColors.WindowColor);
            Set("InputBrush", SystemColors.WindowColor);
            Set("ControlBrush", SystemColors.WindowColor);
            Set("HoverBrush", SystemColors.WindowColor);
            Set("PressedBrush", SystemColors.WindowColor);
            Set("SelectionBrush", SystemColors.WindowColor);
            Set("TextBrush", SystemColors.WindowTextColor);
            Set("MutedTextBrush", SystemColors.WindowTextColor);
            Set("DisabledTextBrush", SystemColors.GrayTextColor);
            Set("LinkBrush", SystemColors.HotTrackColor);
            Set("EdgeBrush", SystemColors.WindowTextColor);
            Set("HoverEdgeBrush", SystemColors.HighlightColor);
            Set("DisabledEdgeBrush", SystemColors.GrayTextColor);
            Set("AccentBrush", SystemColors.HighlightColor);
            Set("AccentHoverBrush", SystemColors.HighlightColor);
            Set("AccentTextBrush", SystemColors.HighlightTextColor);
            return false;
        }

        Color accent = Color.FromRgb(0x00, 0x67, 0xC0);
        Set("AccentBrush", accent);
        Set("AccentHoverBrush", Color.FromRgb(0x1A, 0x78, 0xCC));
        Set("AccentTextBrush", Colors.White);

        if (Plugin.NppGateway.IsDarkModeEnabled() && Plugin.NppGateway.GetDarkModeColors(out DarkModeColors dark))
        {
            // The user can customize these colors in Notepad++
            Set("WindowBrush", FromColorRef(dark.Background));
            Set("InputBrush", FromColorRef(dark.SofterBackground));
            Set("ControlBrush", FromColorRef(dark.SofterBackground));
            Set("HoverBrush", FromColorRef(dark.HotBackground));
            Set("PressedBrush", FromColorRef(dark.PureBackground));
            Set("SelectionBrush", Color.FromArgb(0x80, accent.R, accent.G, accent.B));
            Set("TextBrush", FromColorRef(dark.Text));
            Set("MutedTextBrush", FromColorRef(dark.DarkerText));
            Set("DisabledTextBrush", FromColorRef(dark.DisabledText));
            Set("LinkBrush", FromColorRef(dark.LinkText));
            Set("EdgeBrush", FromColorRef(dark.Edge));
            Set("HoverEdgeBrush", FromColorRef(dark.HotEdge));
            Set("DisabledEdgeBrush", FromColorRef(dark.DisabledEdge));
            return true;
        }

        Set("WindowBrush", Color.FromRgb(0xF7, 0xF7, 0xF7));
        Set("InputBrush", Colors.White);
        Set("ControlBrush", Colors.White);
        Set("HoverBrush", Color.FromRgb(0xEE, 0xF3, 0xF8));
        Set("PressedBrush", Color.FromRgb(0xE0, 0xE8, 0xF0));
        Set("SelectionBrush", Color.FromRgb(0xCF, 0xE4, 0xF7));
        Set("TextBrush", Color.FromRgb(0x1B, 0x1B, 0x1B));
        Set("MutedTextBrush", Color.FromRgb(0x60, 0x60, 0x60));
        Set("DisabledTextBrush", Color.FromRgb(0xA0, 0xA0, 0xA0));
        Set("LinkBrush", accent);
        Set("EdgeBrush", Color.FromRgb(0xC8, 0xC8, 0xC8));
        Set("HoverEdgeBrush", Color.FromRgb(0x8A, 0x8A, 0x8A));
        Set("DisabledEdgeBrush", Color.FromRgb(0xE0, 0xE0, 0xE0));
        return false;
    }

    private void Set(string key, Color color)
    {
        SolidColorBrush brush = new(color);
        brush.Freeze();
        Resources[key] = brush;
    }

    /// <summary>Converts a COLORREF (0x00BBGGRR).</summary>
    private static Color FromColorRef(int color) => Color.FromRgb((byte)color, (byte)(color >> 8), (byte)(color >> 16));

    private void OpenLink(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex)
        {
            Logging.Log(ex);
            _ = MessageBox.Show(this, ex.Message, Plugin.PluginName, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint hWnd, int attribute, ref int value, int size);
}
