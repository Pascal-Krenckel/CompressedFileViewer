using CompressedFileViewer.PluginInfrastructure;
using CompressedFileViewer.Settings;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows;

namespace CompressedFileViewer;
public class Plugin
{
    public static readonly string PluginName = "CompressedFileViewer";
    public static NotepadPPGateway NppGateway { get; } = new();
    public static ScintillaGateway ScintillaGateway => new(PluginBase.GetCurrentScintilla());
    public static FileTracker FileTracker { get; } = new();
    public static Preferences Preferences { get; set; } = new();

    internal static void OnNotification(ScNotification notification)
    {
        try
        {
            switch (notification.Header.Code)
            {
                case (uint)NppMsg.NPPN_FILEOPENED:
                    FileHelper.OpenFile(notification);
                    break;
                case (uint)NppMsg.NPPN_SNAPSHOTDIRTYFILELOADED:
                    FileHelper.SnapshotLoaded(notification.Header.IdFrom);
                    break;
                case (uint)NppMsg.NPPN_FILEBEFORESAVE:
                    Logging.Log("Event: FileBeforeSave");
                    FileHelper.BeforeSave(notification);
                    break;
                case (uint)NppMsg.NPPN_FILESAVED:
                    Logging.Log("Event: FileSaved");
                    FileHelper.FileSaved(notification);
                    if (FileTracker.IsIncluded(notification.Header.IdFrom) || FileTracker.IsExcluded(notification.Header.IdFrom))
                    {
                        // saving under another name can change the compression
                        UpdateStatusbar(notification.Header.IdFrom, true);
                        UpdateCommandChecked(notification.Header.IdFrom);
                    }
                    break;
                case (uint)NppMsg.NPPN_FILECLOSED:
                    FileHelper.Remove(notification.Header.IdFrom);
                    break;
                case (uint)NppMsg.NPPN_BUFFERACTIVATED:
                    FileHelper.CheckReloaded(notification.Header.IdFrom);
                    UpdateStatusbar(notification.Header.IdFrom);
                    UpdateCommandChecked(notification.Header.IdFrom);
                    break;
            }
        }
        catch (Exception ex)
        {
            Logging.Log(ex);
        }
    }


    internal static void PluginInit()
    {
        Logging.Log("Begin: Plugin Init");
        // you have to specify at least one command, no icon needed
        LoadSettings();


        AddCommands();
        Logging.Log("End: Plugin Init");
    }

    /// <summary>
    /// Shows an error message if a command fails. An exception must not reach Notepad++.
    /// </summary>
    private static NppFuncItemDelegate Safe(Action command) => () =>
    {
        try
        {
            command();
        }
        catch (Exception ex)
        {
            Logging.Log(ex);
            _ = MessageBox.Show(ex.Message, PluginName, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    };

    private static void AddCommands()
    {
        using Stream iconStream = typeof(Plugin).Assembly.GetManifestResourceStream(typeof(Plugin).Namespace!+".icons.gzip-filled16.png")!;
        Bitmap icon = (Bitmap)Bitmap.FromStream(iconStream);

        PluginBase.AddCommand("Toogle Compression", Safe(ToogleCompress), icon);
        PluginBase.AddMenuSeperator();
        PluginBase.AddCommand("Compress", Safe(Compress));
        PluginBase.AddCommand("Decompress", Safe(Decompress));
        PluginBase.AddMenuSeperator();
        PluginBase.AddCommand("Show Log", Safe(() => new Windows.Log().ShowDialog()));
        PluginBase.AddMenuSeperator();
        PluginBase.AddCommand("Settings", Safe(ShowSettings));
        PluginBase.AddCommand("About", Safe(() => new Windows.AboutDialog().ShowDialog()));
        PluginBase.AddCommand("Credits", Safe(() => new Windows.Credits().ShowDialog()));
        PluginBase.AddMenuSeperator();

        foreach (CompressionSettings compr in Preferences.EnabledCompressionAlgorithms)
            PluginBase.AddCommand(compr.AlgorithmName, Safe(() =>
            {
                IntPtr bufferId = NppGateway.GetCurrentBufferId();
                CompressionSettings? compressor = Preferences.EnabledCompressionAlgorithms.FirstOrDefault(alg => alg.AlgorithmName == compr.AlgorithmName);

                compressor = FileTracker.GetCompressor(bufferId) == compressor ? null : compressor; // if already compressed (same compressor) disable compression

                CompressionHelper.SetCompression(FileTracker, bufferId, compressor);

                UpdateCommandChecked(bufferId);
                UpdateStatusbar(bufferId, true);
            }));

    }



    private static void ToogleCompress()
    {
        IntPtr bufferId = NppGateway.GetCurrentBufferId();
        CompressionSettings? compressor = Preferences.GetNextCompressor(FileTracker.GetCompressor(bufferId)?.AlgorithmName, Preferences.GetCompressionBySuffix(NppGateway.GetFilePath(bufferId)));

        CompressionHelper.SetCompression(FileTracker, bufferId, compressor);

        UpdateCommandChecked(bufferId);
        UpdateStatusbar(bufferId, true);
    }



    private static string GetEncodingName(Encoding? encoding) => encoding == null ? "" : CompressionHelper.IsAnsi(encoding) ? "ANSI" : encoding.WebName.ToUpper();

    private static void UpdateStatusbar(IntPtr from, bool resetStatusbar = false)
    {
        if (Preferences.UpdateStatusBar)
        {
            if (FileTracker.IsIncluded(from))
            {
                Encoding? enc = FileTracker.GetEncoding(from);
                string str = $"{FileTracker?.GetCompressor(from)?.AlgorithmName}/{GetEncodingName(enc)}";
                if (enc?.GetPreamble().Length > 0)
                    str += " BOM";
                _ = NppGateway.SetStatusBar(NppMsg.STATUSBAR_UNICODE_TYPE, str);
            }
            else if (resetStatusbar)
            {
                Encoding enc = CompressionHelper.ToEncoding((NppEncoding)NppGateway.GetBufferEncoding(from));
                string str = GetEncodingName(enc);
                if (enc.GetPreamble().Length > 0)
                    str += " BOM";
                _ = NppGateway.SetStatusBar(NppMsg.STATUSBAR_UNICODE_TYPE, str);
            }
        }
    }
    private static void UpdateCommandChecked(IntPtr from)
    {
        NppGateway.SetMenuItemCheck(0, FileTracker.IsIncluded(from));
        CompressionSettings? compr = FileTracker.GetCompressor(from);
        foreach (CompressionSettings posCompr in Preferences.EnabledCompressionAlgorithms)
            if (PluginBase._funcItems.Items.Any(cmd => cmd._itemName == posCompr.AlgorithmName)) // no menu item until the next start if it was just enabled
                NppGateway.SetMenuItemCheck(posCompr.AlgorithmName, compr?.AlgorithmName == posCompr.AlgorithmName);
    }

    private static void Compress()
    {
        Windows.CompressDialog compressForm = new()
        {
            CompressionSettings = Preferences.EnabledCompressionAlgorithms.ToArray(),
        };
        if (compressForm.ShowDialog() == true && compressForm.SelectedCompression != null)
        {
            IntPtr bufferId = NppGateway.GetCurrentBufferId();
            CompressionSettings compr = compressForm.SelectedCompression;
            using MemoryStream contentStream = CompressionHelper.GetCurrentContentStream();
            Encoding enc = FileTracker.GetEncoding(bufferId) ?? CompressionHelper.ToEncoding((NppEncoding)NppGateway.GetBufferEncoding(bufferId));
            using MemoryStream encodedContentStream = CompressionHelper.Encode(contentStream, ref enc, compr);
            CompressionHelper.SetEncodedText(encodedContentStream);
            NppGateway.SendMenuEncoding(NppEncoding.UTF8); // Set MenuEncoding to match scintillas internal buffer encoding
                                                           // if it's not UTF-8... who cares
        }
    }

    private static void Decompress()
    {
        Windows.DecompressDialog decompressForm = new()
        {
            CompressionSettings = Preferences.EnabledCompressionAlgorithms.ToArray(),
        };
        if (decompressForm.ShowDialog() == true && decompressForm.SelectedCompression != null)
        {
            _ = NppGateway.GetCurrentBufferId();
            CompressionSettings compr = decompressForm.SelectedCompression;
            using MemoryStream contentStream = CompressionHelper.GetCurrentContentStream();
            using MemoryStream decodedContentStream = CompressionHelper.Decode(contentStream, compr);
            Encoding enc = CompressionHelper.SetDecodedText(decodedContentStream);
            CompressionHelper.SetEncoding(enc);
        }
    }

    #region Settings
    private static void ShowSettings()
    {
        Windows.SettingsDialog window = new() { Preferences = Preferences };
        if (window.ShowDialog() == true)
        {
            Preferences = window.Preferences;
            FileTracker.UpdateCompressors(Preferences);
            SaveSettings();
        }
    }
    private static void LoadSettings()
    {
        string initFilePath = NppGateway.GetPluginsConfigDir();
        _ = Directory.CreateDirectory(initFilePath);
        initFilePath = Path.Combine(initFilePath, PluginName + ".config");
        try
        {
            Preferences = Preferences.Deserialize(initFilePath); Logging.Log("Finished loading settings");
        }
        catch (Exception ex)
        {
            Logging.Log(ex);
            Preferences = Preferences.Default;
        }
        foreach (CompressionSettings alg in Preferences.EnabledCompressionAlgorithms) alg.Initialize();
    }
    private static void SaveSettings()
    {
        string initFilePath = NppGateway.GetPluginsConfigDir();
        _ = Directory.CreateDirectory(initFilePath);
        initFilePath = Path.Combine(initFilePath, PluginName + ".config");
        try { Preferences.Serialize(initFilePath); }
        catch (Exception ex)
        {
            _ = System.Windows.MessageBox.Show(ex.Message, "Error while serialize settings", MessageBoxButton.OK, MessageBoxImage.Error);
            Logging.Log(ex);
        }
    }
    #endregion

    internal static void CleanUp()
    {
        //SaveSettings(); Not Needed, settings are saved when changed. See ShowSettings()
    }


}
