// NPP plugin platform for .Net v0.94.00 by Kasper B. Graversen etc.
using System.Buffers;
using System.Drawing;
using System.Runtime.InteropServices;

namespace CompressedFileViewer.PluginInfrastructure;



/// <summary>
/// This class holds helpers for sending messages defined in the Msgs_h.cs file.
/// Messages Notepad++ marks as deprecated have no helper.
/// </summary>
public class NotepadPPGateway : INotepadPPGateway
{
    private const int Unused = 0;
    private static nint NppHandle => PluginBase.nppData._nppHandle;

    public void FileNew() => Win32.SendMessage(NppHandle, (uint)NppMsg.NPPM_MENUCOMMAND, Unused, NppMenuCmd.IDM_FILE_NEW);

    /// <summary>
    /// Gets the path of the current document.
    /// </summary>
    public string GetCurrentFilePath()
    {
        char[] characters = ArrayPool<char>.Shared.Rent(Win32.MAX_PATH);
        _ = Win32.SendMessage(NppHandle, (uint)NppMsg.NPPM_GETFULLCURRENTPATH, characters.Length, characters);
        int i = characters.AsSpan().IndexOf('\0');
        if (i == -1)
            i = characters.Length;
        string str = new(characters.AsSpan(0, i));
        ArrayPool<char>.Shared.Return(characters);
        return str;
    }

    /// <summary>
    /// Gets the full path of a buffer, or an empty string if the buffer does not exist.
    /// </summary>
    public string GetFilePath(nint bufferId) => QueryString(NppMsg.NPPM_GETFULLPATHFROMBUFFERID, bufferId);

    public void SetCurrentLanguage(LangType language) => Win32.SendMessage(NppHandle, (uint)NppMsg.NPPM_SETCURRENTLANGTYPE, Unused, (int)language);

    /// <summary>Sets the text of a status bar field. Returns true on success.</summary>
    public bool SetStatusBar(NppMsg statusBarType, string str) => Win32.SendMessage(NppHandle, (uint)NppMsg.NPPM_SETSTATUSBAR, (int)statusBarType, str) != IntPtr.Zero;

    public long GetBufferEncoding(nint bufferId) => Win32.SendMessage(NppHandle, NppMsg.NPPM_GETBUFFERENCODING, bufferId, 0);

    public void SetMenuItemCheck(int cmdIndex, bool @checked) => Win32.SendMessage(NppHandle, NppMsg.NPPM_SETMENUITEMCHECK, PluginBase._funcItems.Items[cmdIndex]._cmdID, @checked ? 1 : 0);

    public void SendMenuEncoding(NppEncoding enc)
    {
        switch (enc)
        {
            case NppEncoding.ANSI:
                _ = Win32.SendMessage(NppHandle, NppMsg.NPPM_MENUCOMMAND, 0, (int)NppMenuCmd.IDM_FORMAT_ANSI);
                break;
            case NppEncoding.UTF8_BOM:
                _ = Win32.SendMessage(NppHandle, NppMsg.NPPM_MENUCOMMAND, 0, (int)NppMenuCmd.IDM_FORMAT_UTF_8);
                break;
            case NppEncoding.UTF16_LE:
                _ = Win32.SendMessage(NppHandle, NppMsg.NPPM_MENUCOMMAND, 0, (int)NppMenuCmd.IDM_FORMAT_UCS_2LE);
                break;
            case NppEncoding.UTF16_BE:
                _ = Win32.SendMessage(NppHandle, NppMsg.NPPM_MENUCOMMAND, 0, (int)NppMenuCmd.IDM_FORMAT_UCS_2BE);
                break;
            case NppEncoding.UTF8:
                _ = Win32.SendMessage(NppHandle, NppMsg.NPPM_MENUCOMMAND, 0, (int)NppMenuCmd.IDM_FORMAT_AS_UTF_8);
                break;
        }
    }

    public void SetMenuItemCheck(string commandName, bool @checked) => Win32.SendMessage(NppHandle, NppMsg.NPPM_SETMENUITEMCHECK, PluginBase._funcItems.Items.First(cmd => cmd._itemName == commandName)._cmdID, @checked ? 1 : 0);
    public void SetMenuItemCheck(FuncItem cmd, bool @checked) => Win32.SendMessage(NppHandle, NppMsg.NPPM_SETMENUITEMCHECK, cmd._cmdID, @checked ? 1 : 0);


    public nint GetCurrentBufferId() => Win32.SendMessage(NppHandle, NppMsg.NPPM_GETCURRENTBUFFERID, 0, 0);

    public void MakeCurrentBufferDirty() => Win32.SendMessage(NppHandle, NppMsg.NPPM_MAKECURRENTBUFFERDIRTY, 0, 0);

    public void SwitchToFile(string path) => Win32.SendMessage(NppHandle, NppMsg.NPPM_SWITCHTOFILE, 0, path);

    public void SwitchToFile(string path, nint bufferId) => SendString(NppMsg.NPPM_SWITCHTOFILE, bufferId, path);

    public void SaveCurrentFile() => Win32.SendMessage(NppHandle, NppMsg.NPPM_SAVECURRENTFILE, 0, 0);


    /// <summary>
    /// Set an icon for a command. Use the right <see cref="PluginBase.AddCommand(string, NppFuncItemDelegate, Bitmap, Bitmap)"/> function.
    /// </summary>
    /// <param name="cmdId">The command id. Make sure it is the right id <see cref="FuncItem._cmdID"/></param>
    /// <param name="icon"></param>
    /// <param name="iconDarkMode"></param>
    public void SetToolbarIcon(int cmdId, Bitmap icon, Bitmap iconDarkMode)
    {
        ToolbarIcons toolbar = new();
        toolbar.hToolbarBmp = icon.GetHbitmap();
        toolbar.hToolbarIcon = icon.GetHicon();
        toolbar.hToolbarIconDarkMode = iconDarkMode.GetHicon();
        IntPtr pTbIcons = Marshal.AllocHGlobal(Marshal.SizeOf<ToolbarIcons>());
        Marshal.StructureToPtr(toolbar, pTbIcons, false);
        _ = Win32.SendMessage(NppHandle, (uint)NppMsg.NPPM_ADDTOOLBARICON_FORDARKMODE, cmdId, pTbIcons);
        Marshal.FreeHGlobal(pTbIcons);
    }

    /// <summary>
    /// Set an icon for a command. Use the right <see cref="PluginBase.AddCommand(string, NppFuncItemDelegate, Bitmap, Bitmap)"/> function.
    /// </summary>
    /// <param name="cmdId">The command id. Make sure it is the right id <see cref="FuncItem._cmdID"/></param>
    /// <param name="icon"></param>
    /// <param name="iconDarkMode"></param>
    public void SetToolbarIcon(int cmdId, Bitmap icon)
    {
        ToolbarIcons toolbar = new();
        toolbar.hToolbarBmp = icon.GetHbitmap();
        toolbar.hToolbarIconDarkMode = toolbar.hToolbarIcon = icon.GetHicon();
        IntPtr pTbIcons = Marshal.AllocHGlobal(Marshal.SizeOf<ToolbarIcons>());
        Marshal.StructureToPtr(toolbar, pTbIcons, false);
        _ = Win32.SendMessage(NppHandle, (uint)NppMsg.NPPM_ADDTOOLBARICON_FORDARKMODE, cmdId, pTbIcons);
        Marshal.FreeHGlobal(pTbIcons);
    }

    #region Helpers

    private static nint Send(NppMsg msg, nint wParam = 0, nint lParam = 0) => Win32.SendMessage(NppHandle, (uint)msg, wParam, lParam);

    private static bool SendBool(NppMsg msg, nint wParam = 0, nint lParam = 0) => Send(msg, wParam, lParam) != 0;

    private static nint ToParam(bool value) => value ? 1 : 0;

    /// <summary>Sends a message with a string as lParam. null is passed as NULL.</summary>
    private static unsafe nint SendString(NppMsg msg, nint wParam, string? lParam)
    {
        fixed (char* p = lParam)
            return Send(msg, wParam, (nint)p);
    }

    /// <summary>Sends a message with a string as wParam. null is passed as NULL.</summary>
    private static unsafe nint SendString(NppMsg msg, string? wParam, nint lParam)
    {
        fixed (char* p = wParam)
            return Send(msg, (nint)p, lParam);
    }

    /// <summary>
    /// For messages that return the string length if lParam is NULL.
    /// wParam is <paramref name="id"/>, or the buffer size if there is no id.
    /// </summary>
    private static unsafe string QueryString(NppMsg msg, nint? id = null)
    {
        int length = (int)Send(msg, id ?? 0, 0);
        if (length <= 0) // 0: empty or not available, -1: unknown id
            return string.Empty;
        char[] buffer = new char[length + 1];
        fixed (char* p = buffer)
        {
            _ = Send(msg, id ?? buffer.Length, (nint)p);
            return new string(p);
        }
    }

    /// <summary>For the RUNCOMMAND_USER messages, which can not be asked for the string length.</summary>
    private static unsafe string QueryRunCommandString(NppMsg msg)
    {
        char[] buffer = ArrayPool<char>.Shared.Rent(Win32.MAX_PATH);
        try
        {
            fixed (char* p = buffer)
                return SendBool(msg, buffer.Length, (nint)p) ? new string(p) : string.Empty;
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    private static unsafe bool Allocate(NppMsg msg, int count, out int firstId)
    {
        int start = 0;
        bool success = SendBool(msg, count, (nint)(&start));
        firstId = start;
        return success;
    }

    #endregion

    #region Files and buffers

    /// <summary>Opens a file, or activates it if it is already open.</summary>
    public bool OpenFile(string path) => SendString(NppMsg.NPPM_DOOPEN, 0, path) != 0;

    /// <summary>Reloads an open file.</summary>
    /// <param name="path">The full path of the file.</param>
    /// <param name="withAlert">Whether the user has to confirm the reload.</param>
    public bool ReloadFile(string path, bool withAlert) => SendString(NppMsg.NPPM_RELOADFILE, ToParam(withAlert), path) != 0;

    /// <summary>Reloads a buffer.</summary>
    /// <param name="bufferId">The buffer to reload.</param>
    /// <param name="withAlert">Whether the user has to confirm the reload.</param>
    public bool ReloadBuffer(nint bufferId, bool withAlert) => SendBool(NppMsg.NPPM_RELOADBUFFERID, bufferId, ToParam(withAlert));

    /// <summary>Saves an open file.</summary>
    /// <param name="path">The full path of the file.</param>
    public bool SaveFile(string path) => SendString(NppMsg.NPPM_SAVEFILE, 0, path) != 0;

    /// <summary>Saves the current file under another name.</summary>
    /// <param name="path">The full path to save to.</param>
    /// <param name="asCopy">true for "Save a Copy As...", false for "Save As...".</param>
    public bool SaveCurrentFileAs(string path, bool asCopy) => SendString(NppMsg.NPPM_SAVECURRENTFILEAS, ToParam(asCopy), path) != 0;

    /// <summary>Saves all open files. Returns false if there was nothing to save.</summary>
    public bool SaveAllFiles() => SendBool(NppMsg.NPPM_SAVEALLFILES);

    /// <summary>Gets the number of open files in both views.</summary>
    public int GetOpenFileCount() => (int)Send(NppMsg.NPPM_GETNBOPENFILES, 0, (nint)NppMsg.ALL_OPEN_FILES);

    /// <summary>Gets the number of open files in a view.</summary>
    public int GetOpenFileCount(NppView view) => (int)Send(NppMsg.NPPM_GETNBOPENFILES, 0, (nint)(view == NppView.Main ? NppMsg.PRIMARY_VIEW : NppMsg.SECOND_VIEW));

    /// <summary>Gets the full paths of all open files in a view.</summary>
    public List<string> GetOpenFilePaths(NppView view)
    {
        int count = GetOpenFileCount(view);
        List<string> paths = new(count);
        for (int i = 0; i < count; i++)
        {
            nint bufferId = GetBufferIdFromPosition(view, i);
            if (bufferId != 0)
                paths.Add(GetFilePath(bufferId));
        }
        return paths;
    }

    /// <summary>Gets the buffer at a tab position, or 0 if the position is invalid.</summary>
    public nint GetBufferIdFromPosition(NppView view, int index) => Send(NppMsg.NPPM_GETBUFFERIDFROMPOS, index, (nint)view);

    /// <summary>Gets the tab position of a buffer. Returns false if the buffer does not exist.</summary>
    /// <param name="bufferId">The buffer to search.</param>
    /// <param name="priorityView">The view that is searched first.</param>
    /// <param name="view">The view that contains the buffer.</param>
    /// <param name="index">The 0-based index in this view.</param>
    public bool GetPositionFromBufferId(nint bufferId, NppView priorityView, out NppView view, out int index)
    {
        // the 2 highest bits are the view, the other 30 bits are the index
        int position = (int)Send(NppMsg.NPPM_GETPOSFROMBUFFERID, bufferId, (nint)priorityView);
        bool found = position != -1;
        view = found ? (NppView)((position >> 30) & 0x3) : NppView.Main;
        index = found ? position & 0x3FFFFFFF : -1;
        return found;
    }

    /// <summary>Gets the language of the current document.</summary>
    public unsafe LangType GetCurrentLanguage()
    {
        int language = 0;
        _ = Send(NppMsg.NPPM_GETCURRENTLANGTYPE, 0, (nint)(&language));
        return (LangType)language;
    }

    /// <summary>Gets the language of a buffer, or (LangType)(-1) if the buffer does not exist.</summary>
    public LangType GetBufferLanguage(nint bufferId) => (LangType)(int)Send(NppMsg.NPPM_GETBUFFERLANGTYPE, bufferId);

    /// <summary>Sets the language of a buffer. L_USER and L_EXTERNAL are not supported.</summary>
    public bool SetBufferLanguage(nint bufferId, LangType language) => SendBool(NppMsg.NPPM_SETBUFFERLANGTYPE, bufferId, (nint)language);

    /// <summary>Sets the encoding of a buffer. This is only possible for new, unedited files.</summary>
    public bool SetBufferEncoding(nint bufferId, NppEncoding encoding) => SendBool(NppMsg.NPPM_SETBUFFERENCODING, bufferId, (nint)encoding);

    /// <summary>Gets the end of line format of a buffer.</summary>
    public EolFormat GetBufferEolFormat(nint bufferId) => (EolFormat)(int)Send(NppMsg.NPPM_GETBUFFERFORMAT, bufferId);

    /// <summary>Sets the end of line format of a buffer.</summary>
    public bool SetBufferEolFormat(nint bufferId, EolFormat format) => SendBool(NppMsg.NPPM_SETBUFFERFORMAT, bufferId, (nint)format);

    /// <summary>Changes the current buffer of a view to UTF-8. Returns the new encoding.</summary>
    public NppEncoding EncodeToUtf8(NppView view) => (NppEncoding)(int)Send(NppMsg.NPPM_ENCODESCI, (nint)view);

    /// <summary>Changes the current buffer of a view to ANSI. Returns the old encoding.</summary>
    public NppEncoding DecodeToAnsi(NppView view) => (NppEncoding)(int)Send(NppMsg.NPPM_DECODESCI, (nint)view);

    /// <summary>Renames an untitled tab.</summary>
    /// <param name="bufferId">The buffer of the tab, or -1 for the current tab.</param>
    /// <param name="name">The new name.</param>
    public bool SetUntitledName(nint bufferId, string name) => SendString(NppMsg.NPPM_SETUNTITLEDNAME, bufferId, name) != 0;

    #endregion

    #region Sessions

    /// <summary>Gets the number of files in a session file.</summary>
    /// <param name="sessionPath">The full path of the session file.</param>
    /// <param name="isValidXml">Whether the session file could be read.</param>
    public unsafe int GetSessionFileCount(string sessionPath, out bool isValidXml)
    {
        int valid = 0;
        int count = (int)SendString(NppMsg.NPPM_GETNBSESSIONFILES, (nint)(&valid), sessionPath);
        isValidXml = valid != 0;
        return count;
    }

    /// <summary>Gets the full paths of the files in a session file, without opening them.</summary>
    /// <param name="sessionPath">The full path of the session file.</param>
    public List<string> GetSessionFiles(string sessionPath)
    {
        int count = GetSessionFileCount(sessionPath, out _);
        if (count <= 0)
            return [];
        // Notepad++ does not check the buffer size, so every buffer has to fit the longest possible path
        using ClikeStringArray files = new(count, (Win32.MAX_PATH + 1) * sizeof(char));
        return SendString(NppMsg.NPPM_GETSESSIONFILES, files.NativePointer, sessionPath) != 0 ? files.ManagedStringsUnicode : [];
    }

    /// <summary>Creates a session file for the given files. They do not have to be open.</summary>
    /// <param name="sessionPath">The full path of the session file.</param>
    /// <param name="files">The full paths of the files.</param>
    public unsafe bool SaveSession(string sessionPath, IEnumerable<string> files)
    {
        List<string> paths = files.ToList();
        using ClikeStringArray nativePaths = new(paths);
        fixed (char* pSessionPath = sessionPath)
        {
            SessionInfo info = new()
            {
                sessionFilePathName = (nint)pSessionPath,
                nbFile = paths.Count,
                files = nativePaths.NativePointer
            };
            return SendBool(NppMsg.NPPM_SAVESESSION, 0, (nint)(&info));
        }
    }

    /// <summary>Saves the currently open files as a session file.</summary>
    public bool SaveCurrentSession(string sessionPath) => SendString(NppMsg.NPPM_SAVECURRENTSESSION, 0, sessionPath) != 0;

    /// <summary>Opens all files of a session file.</summary>
    public void LoadSession(string sessionPath) => SendString(NppMsg.NPPM_LOADSESSION, 0, sessionPath);

    #endregion

    #region Views and tabs

    /// <summary>Gets the active view.</summary>
    public NppView GetCurrentView() => (NppView)(int)Send(NppMsg.NPPM_GETCURRENTVIEW);

    /// <summary>Gets the index of the active tab in a view, or -1 if the view is hidden.</summary>
    public int GetCurrentDocIndex(NppView view) => (int)Send(NppMsg.NPPM_GETCURRENTDOCINDEX, 0, (nint)view);

    /// <summary>Activates a tab.</summary>
    public void ActivateDoc(NppView view, int index) => Send(NppMsg.NPPM_ACTIVATEDOC, (nint)view, index);

    /// <summary>Activates a tab and opens its context menu.</summary>
    public void TriggerTabbarContextMenu(NppView view, int index) => Send(NppMsg.NPPM_TRIGGERTABBARCONTEXTMENU, (nint)view, index);

    /// <summary>Gets the color of the active tab in the active view.</summary>
    public TabColor GetCurrentTabColor() => (TabColor)(int)Send(NppMsg.NPPM_GETTABCOLORID, -1, -1);

    /// <summary>Gets the color of a tab.</summary>
    /// <param name="view">The view of the tab.</param>
    /// <param name="index">The 0-based index of the tab, or -1 for the active tab of the view.</param>
    public TabColor GetTabColor(NppView view, int index) => (TabColor)(int)Send(NppMsg.NPPM_GETTABCOLORID, (nint)view, index);

    #endregion

    #region Caret and current document

    /// <summary>Gets the 0-based line of the caret.</summary>
    public int GetCurrentLine() => (int)Send(NppMsg.NPPM_GETCURRENTLINE);

    /// <summary>Gets the 0-based column of the caret.</summary>
    public int GetCurrentColumn() => (int)Send(NppMsg.NPPM_GETCURRENTCOLUMN);

    /// <summary>Gets the text of the current line. Notepad++ limits the length.</summary>
    public string GetCurrentLineText() => QueryRunCommandString(NppMsg.NPPM_GETCURRENTLINESTR);

    /// <summary>Gets the selected text, or the word under the caret. Notepad++ limits the length.</summary>
    public string GetCurrentWord() => QueryRunCommandString(NppMsg.NPPM_GETCURRENTWORD);

    /// <summary>Gets the file name under the caret.</summary>
    public string GetFileNameAtCursor() => QueryRunCommandString(NppMsg.NPPM_GETFILENAMEATCURSOR);

    /// <summary>Gets the directory of the current document.</summary>
    public string GetCurrentDirectory() => QueryRunCommandString(NppMsg.NPPM_GETCURRENTDIRECTORY);

    /// <summary>Gets the file name of the current document, including the extension.</summary>
    public string GetCurrentFileName() => QueryRunCommandString(NppMsg.NPPM_GETFILENAME);

    /// <summary>Gets the file name of the current document without the extension.</summary>
    public string GetCurrentFileNameWithoutExtension() => QueryRunCommandString(NppMsg.NPPM_GETNAMEPART);

    /// <summary>Gets the extension of the current document.</summary>
    public string GetCurrentFileExtension() => QueryRunCommandString(NppMsg.NPPM_GETEXTPART);

    #endregion

    #region Notepad++ paths and version

    /// <summary>Gets the directory of notepad++.exe.</summary>
    public string GetNppDirectory() => QueryRunCommandString(NppMsg.NPPM_GETNPPDIRECTORY);

    /// <summary>Gets the full path of notepad++.exe.</summary>
    public string GetNppFullFilePath() => QueryRunCommandString(NppMsg.NPPM_GETNPPFULLFILEPATH);

    /// <summary>Gets the directory in which plugins should store their settings.</summary>
    public string GetPluginsConfigDir() => QueryString(NppMsg.NPPM_GETPLUGINSCONFIGDIR);

    /// <summary>Gets the root directory of all plugins. Append the plugin name to get the directory of your plugin.</summary>
    public string GetPluginHomePath() => QueryString(NppMsg.NPPM_GETPLUGINHOMEPATH);

    /// <summary>Gets the "settings on cloud" path, or an empty string if it is not set.</summary>
    public string GetSettingsOnCloudPath() => QueryString(NppMsg.NPPM_GETSETTINGSONCLOUDPATH);

    /// <summary>Gets the directory of the active Notepad++ settings. For plugin settings use <see cref="GetPluginsConfigDir"/>.</summary>
    public string GetNppSettingsDirPath() => QueryString(NppMsg.NPPM_GETNPPSETTINGSDIRPATH);

    /// <summary>Gets the command line of Notepad++.</summary>
    public string GetCurrentCommandLine() => QueryString(NppMsg.NPPM_GETCURRENTCMDLINE);

    /// <summary>Gets whether plugins may be loaded from the AppData directory.</summary>
    public bool GetAppDataPluginsAllowed() => SendBool(NppMsg.NPPM_GETAPPDATAPLUGINSALLOWED);

    /// <summary>
    /// Gets the version of Notepad++. The minor part has three digits, so versions can be compared:
    /// 8.9.6.4 is (8, 964) and 6.9 is (6, 900).
    /// </summary>
    public (int Major, int Minor) GetNppVersion()
    {
        int version = (int)Send(NppMsg.NPPM_GETNPPVERSION, 1);
        return ((version >> 16) & 0xFFFF, version & 0xFFFF);
    }

    /// <summary>Gets the version of Windows.</summary>
    public WinVer GetWindowsVersion() => (WinVer)(int)Send(NppMsg.NPPM_GETWINDOWSVERSION);

    /// <summary>Disables the auto-update of Notepad++.</summary>
    public void DisableAutoUpdate() => Send(NppMsg.NPPM_DISABLEAUTOUPDATE);

    #endregion

    #region Languages and localization

    /// <summary>Gets the name of a language.</summary>
    public string GetLanguageName(LangType language) => QueryString(NppMsg.NPPM_GETLANGUAGENAME, (nint)language);

    /// <summary>Gets the short description of a language.</summary>
    public string GetLanguageDescription(LangType language) => QueryString(NppMsg.NPPM_GETLANGUAGEDESC, (nint)language);

    /// <summary>Gets the number of user defined languages.</summary>
    /// <param name="firstMenuId">The first menu id of the user defined languages.</param>
    public unsafe int GetUserLanguageCount(out int firstMenuId)
    {
        int menuId = 0;
        int count = (int)Send(NppMsg.NPPM_GETNBUSERLANG, 0, (nint)(&menuId));
        firstMenuId = menuId;
        return count;
    }

    /// <summary>Gets the code page of the current localization.</summary>
    public int GetCurrentNativeLangEncoding() => (int)Send(NppMsg.NPPM_GETCURRENTNATIVELANGENCODING);

    /// <summary>
    /// Gets the file name of the current localization, or an empty string if none is applied.
    /// Use it after <see cref="NppMsg.NPPN_READY"/>.
    /// </summary>
    public unsafe string GetNativeLangFileName()
    {
        // in contrast to all other messages this one uses char instead of wchar_t
        int length = (int)Send(NppMsg.NPPM_GETNATIVELANGFILENAME);
        if (length <= 0)
            return string.Empty;
        byte[] buffer = new byte[length + 1];
        fixed (byte* p = buffer)
        {
            _ = Send(NppMsg.NPPM_GETNATIVELANGFILENAME, buffer.Length, (nint)p);
            return Marshal.PtrToStringAnsi((nint)p) ?? string.Empty;
        }
    }

    /// <summary>Gets the auto-indentation mode of an external language. Returns false if the language is not installed.</summary>
    public unsafe bool GetExternalLexerAutoIndentMode(string languageName, out ExternalLexerAutoIndentMode mode)
    {
        int value = 0;
        bool success = SendString(NppMsg.NPPM_GETEXTERNALLEXERAUTOINDENTMODE, languageName, (nint)(&value)) != 0;
        mode = (ExternalLexerAutoIndentMode)value;
        return success;
    }

    /// <summary>Sets the auto-indentation mode of an external language. Returns false if the language is not installed.</summary>
    public bool SetExternalLexerAutoIndentMode(string languageName, ExternalLexerAutoIndentMode mode) => SendString(NppMsg.NPPM_SETEXTERNALLEXERAUTOINDENTMODE, languageName, (nint)mode) != 0;

    /// <summary>Gets whether auto-indentation is enabled in the preferences.</summary>
    public bool IsAutoIndentOn() => SendBool(NppMsg.NPPM_ISAUTOINDENTON);

    #endregion

    #region Menu, commands and shortcuts

    /// <summary>Executes a menu command of Notepad++.</summary>
    public void MenuCommand(NppMenuCmd command) => MenuCommand((int)command);

    /// <summary>Executes a menu command by its id.</summary>
    public void MenuCommand(int cmdId) => Send(NppMsg.NPPM_MENUCOMMAND, 0, cmdId);

    /// <summary>Gets the handle (HMENU) of the main menu.</summary>
    public nint GetMainMenuHandle() => Send(NppMsg.NPPM_GETMENUHANDLE, (nint)NppMsg.NPPMAINMENU);

    /// <summary>Gets the handle (HMENU) of the plugins menu.</summary>
    public nint GetPluginMenuHandle() => Send(NppMsg.NPPM_GETMENUHANDLE, (nint)NppMsg.NPPPLUGINMENU);

    /// <summary>Gets the current shortcut of a plugin command. Returns false if it has no active shortcut.</summary>
    /// <param name="cmdId">The command id, see <see cref="FuncItem._cmdID"/>.</param>
    /// <param name="shortcut">The shortcut.</param>
    public unsafe bool GetShortcutByCmdId(int cmdId, out ShortcutKey shortcut)
    {
        ShortcutKey key = default;
        bool success = SendBool(NppMsg.NPPM_GETSHORTCUTBYCMDID, cmdId, (nint)(&key));
        shortcut = key;
        return success;
    }

    /// <summary>Removes the shortcut of a plugin command.</summary>
    /// <param name="cmdId">The command id, see <see cref="FuncItem._cmdID"/>.</param>
    public bool RemoveShortcutByCmdId(int cmdId) => SendBool(NppMsg.NPPM_REMOVESHORTCUTBYCMDID, cmdId);

    /// <summary>Gets the state of the macro recorder.</summary>
    public MacroStatus GetCurrentMacroStatus() => (MacroStatus)(int)Send(NppMsg.NPPM_GETCURRENTMACROSTATUS);

    /// <summary>Opens the Find in Files dialog.</summary>
    /// <param name="directory">The directory to search, or null to keep the current value.</param>
    /// <param name="filter">The file filter, or null to keep the current value.</param>
    public unsafe void LaunchFindInFilesDialog(string? directory, string? filter)
    {
        fixed (char* pDirectory = directory)
            _ = SendString(NppMsg.NPPM_LAUNCHFINDINFILESDLG, (nint)pDirectory, filter);
    }

    #endregion

    #region Id allocation

    /// <summary>Reserves consecutive menu command ids.</summary>
    /// <param name="count">The number of ids.</param>
    /// <param name="firstId">The first reserved id, or 0 on failure.</param>
    public bool AllocateCmdIds(int count, out int firstId) => Allocate(NppMsg.NPPM_ALLOCATECMDID, count, out firstId);

    /// <summary>Reserves consecutive Scintilla marker numbers.</summary>
    /// <param name="count">The number of markers.</param>
    /// <param name="firstId">The first reserved marker, or 0 on failure.</param>
    public bool AllocateMarkers(int count, out int firstId) => Allocate(NppMsg.NPPM_ALLOCATEMARKER, count, out firstId);

    /// <summary>Reserves consecutive Scintilla indicator numbers.</summary>
    /// <param name="count">The number of indicators.</param>
    /// <param name="firstId">The first reserved indicator, or 0 on failure.</param>
    public bool AllocateIndicators(int count, out int firstId) => Allocate(NppMsg.NPPM_ALLOCATEINDICATOR, count, out firstId);

    /// <summary>Gets the marker number Notepad++ uses for bookmarks.</summary>
    public int GetBookmarkId() => (int)Send(NppMsg.NPPM_GETBOOKMARKID);

    #endregion

    #region User interface

    /// <summary>Shows or hides the tab bar. Returns whether it was hidden before.</summary>
    public bool HideTabBar(bool hide) => SendBool(NppMsg.NPPM_HIDETABBAR, 0, ToParam(hide));

    public bool IsTabBarHidden() => SendBool(NppMsg.NPPM_ISTABBARHIDDEN);

    /// <summary>Shows or hides the toolbar. Returns whether it was hidden before.</summary>
    public bool HideToolbar(bool hide) => SendBool(NppMsg.NPPM_HIDETOOLBAR, 0, ToParam(hide));

    public bool IsToolbarHidden() => SendBool(NppMsg.NPPM_ISTOOLBARHIDDEN);

    /// <summary>Shows or hides the menu bar. Returns whether it was hidden before.</summary>
    public bool HideMenu(bool hide) => SendBool(NppMsg.NPPM_HIDEMENU, 0, ToParam(hide));

    public bool IsMenuHidden() => SendBool(NppMsg.NPPM_ISMENUHIDDEN);

    /// <summary>Shows or hides the status bar. Returns whether it was hidden before.</summary>
    public bool HideStatusBar(bool hide) => SendBool(NppMsg.NPPM_HIDESTATUSBAR, 0, ToParam(hide));

    public bool IsStatusBarHidden() => SendBool(NppMsg.NPPM_ISSTATUSBARHIDDEN);

    /// <summary>Shows or hides the Document List panel.</summary>
    public void ShowDocList(bool show) => Send(NppMsg.NPPM_SHOWDOCLIST, 0, ToParam(show));

    public bool IsDocListShown() => SendBool(NppMsg.NPPM_ISDOCLISTSHOWN);

    /// <summary>Hides or shows the extension column of the Document List.</summary>
    public void DisableDocListExtensionColumn(bool disable) => Send(NppMsg.NPPM_DOCLISTDISABLEEXTCOLUMN, 0, ToParam(disable));

    /// <summary>Hides or shows the path column of the Document List.</summary>
    public void DisableDocListPathColumn(bool disable) => Send(NppMsg.NPPM_DOCLISTDISABLEPATHCOLUMN, 0, ToParam(disable));

    /// <summary>Gets the default foreground color of the editor.</summary>
    public Colour GetEditorDefaultForegroundColor() => new((int)Send(NppMsg.NPPM_GETEDITORDEFAULTFOREGROUNDCOLOR));

    /// <summary>Gets the default background color of the editor.</summary>
    public Colour GetEditorDefaultBackgroundColor() => new((int)Send(NppMsg.NPPM_GETEDITORDEFAULTBACKGROUNDCOLOR));

    /// <summary>Enables or disables the LCD optimized font quality.</summary>
    public void SetSmoothFont(bool smooth) => Send(NppMsg.NPPM_SETSMOOTHFONT, 0, ToParam(smooth));

    /// <summary>Adds or removes the sunken border of the editor.</summary>
    public void SetEditorBorderEdge(bool withBorder) => Send(NppMsg.NPPM_SETEDITORBORDEREDGE, 0, ToParam(withBorder));

    public bool SetLineNumberWidthMode(LineNumberWidthMode mode) => SendBool(NppMsg.NPPM_SETLINENUMBERWIDTHMODE, 0, (nint)mode);

    public LineNumberWidthMode GetLineNumberWidthMode() => (LineNumberWidthMode)(int)Send(NppMsg.NPPM_GETLINENUMBERWIDTHMODE);

    /// <summary>Gets the toolbar icon set selected by the user.</summary>
    public ToolbarIconSet GetToolbarIconSet() => (ToolbarIconSet)(int)Send(NppMsg.NPPM_GETTOOLBARICONSETCHOICE);

    #endregion

    #region Dark mode

    public bool IsDarkModeEnabled() => SendBool(NppMsg.NPPM_ISDARKMODEENABLED);

    /// <summary>Gets the colors of the dark mode.</summary>
    public unsafe bool GetDarkModeColors(out DarkModeColors colors)
    {
        DarkModeColors result = default;
        bool success = SendBool(NppMsg.NPPM_GETDARKMODECOLORS, sizeof(DarkModeColors), (nint)(&result));
        colors = result;
        return success;
    }

    /// <summary>
    /// Applies the generic dark mode to a dialog. Docking panels do not need this.
    /// According to Notepad++ this might not work properly in C# plugins.
    /// </summary>
    /// <returns>The flags that were applied successfully.</returns>
    public uint DarkModeSubclassAndTheme(NppDarkModeFlags flags, nint hwnd) => unchecked((uint)Send(NppMsg.NPPM_DARKMODESUBCLASSANDTHEME, (nint)flags, hwnd));

    #endregion

    #region Dialogs and docking

    /// <summary>
    /// Registers a modeless dialog, so that it receives keys like TAB or Ctrl-C.
    /// Unregister it before it is destroyed.
    /// </summary>
    public bool RegisterModelessDialog(nint hwnd) => SendBool(NppMsg.NPPM_MODELESSDIALOG, (nint)NppMsg.MODELESSDIALOGADD, hwnd);

    /// <summary>Unregisters a modeless dialog.</summary>
    /// <remarks>In contrast to the documentation, Notepad++ returns NULL if the dialog was removed and the handle otherwise.</remarks>
    public bool UnregisterModelessDialog(nint hwnd) => Send(NppMsg.NPPM_MODELESSDIALOG, (nint)NppMsg.MODELESSDIALOGREMOVE, hwnd) == 0;

    /// <summary>Registers a dialog as dockable. Call this once per dialog.</summary>
    /// <remarks>
    /// Notepad++ keeps the string pointers in <paramref name="data"/> for as long as the dialog exists.
    /// The native copy is therefore intentionally never freed.
    /// </remarks>
    public void RegisterDockableDialog(NppTbData data)
    {
        nint pData = Marshal.AllocHGlobal(Marshal.SizeOf<NppTbData>());
        Marshal.StructureToPtr(data, pData, false);
        _ = Send(NppMsg.NPPM_DMMREGASDCKDLG, 0, pData);
    }

    /// <summary>Shows a dockable dialog.</summary>
    public void ShowDockableDialog(nint hwnd) => Send(NppMsg.NPPM_DMMSHOW, 0, hwnd);

    /// <summary>Hides a dockable dialog.</summary>
    public void HideDockableDialog(nint hwnd) => Send(NppMsg.NPPM_DMMHIDE, 0, hwnd);

    /// <summary>Redraws a dockable dialog.</summary>
    public void UpdateDockableDialog(nint hwnd) => Send(NppMsg.NPPM_DMMUPDATEDISPINFO, 0, hwnd);

    /// <summary>Switches to the tab of a dockable dialog.</summary>
    /// <param name="name">The name used to register the dialog, see <see cref="NppTbData.pszName"/>.</param>
    public void ViewDockableDialogTab(string name) => SendString(NppMsg.NPPM_DMMVIEWOTHERTAB, 0, name);

    /// <summary>Gets the handle of a dockable dialog, which may belong to another plugin. Returns 0 if there is none.</summary>
    /// <param name="windowName">The name of the dialog, or null for the first dialog of the plugin.</param>
    /// <param name="moduleName">The file name of the plugin, including ".dll".</param>
    public unsafe nint GetDockableDialogHandle(string? windowName, string moduleName)
    {
        fixed (char* pWindowName = windowName)
            return SendString(NppMsg.NPPM_DMMGETPLUGINHWNDBYNAME, (nint)pWindowName, moduleName);
    }

    #endregion

    #region Scintilla and other plugins

    /// <summary>Creates a Scintilla control. Notepad++ destroys it on exit.</summary>
    /// <param name="parent">The parent window, or 0 for Notepad++.</param>
    public nint CreateScintillaHandle(nint parent) => Send(NppMsg.NPPM_CREATESCINTILLAHANDLE, 0, parent);

    /// <summary>Creates a Lexilla lexer (ILexer*) for a control created with <see cref="CreateScintillaHandle"/>.</summary>
    public nint CreateLexer(string lexerName) => SendString(NppMsg.NPPM_CREATELEXER, 0, lexerName);

    /// <summary>
    /// Adds flags (SC_MOD_*) for which plugins receive SCN_MODIFIED.
    /// Call this only once, in or after <see cref="NppMsg.NPPN_READY"/>.
    /// </summary>
    public void AddScnModifiedFlags(int flags) => Send(NppMsg.NPPM_ADDSCNMODIFIEDFLAGS, 0, flags);

    /// <summary>Sends a message to another plugin. Returns false if the plugin was not found.</summary>
    /// <param name="destModuleName">The file name of the other plugin, including ".dll".</param>
    /// <param name="srcModuleName">The file name of this plugin, including ".dll".</param>
    /// <param name="internalMsg">The message id, defined by the other plugin.</param>
    /// <param name="info">The data, defined by the other plugin.</param>
    public unsafe bool SendMessageToPlugin(string destModuleName, string srcModuleName, int internalMsg, nint info)
    {
        fixed (char* pSrc = srcModuleName)
        {
            CommunicationInfo communicationInfo = new()
            {
                internalMsg = internalMsg,
                srcModuleName = (nint)pSrc,
                info = info
            };
            return SendString(NppMsg.NPPM_MSGTOPLUGIN, destModuleName, (nint)(&communicationInfo)) != 0;
        }
    }

    #endregion
}

/// <summary>
/// This class holds helpers for sending messages defined in the Resource_h.cs file. It is at the moment
/// incomplete. Please help fill in the blanks.
/// </summary>
internal class NppResource
{
    private const int Unused = 0;

    public void ClearIndicator() => Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)Resource.NPPM_INTERNAL_CLEARINDICATOR, Unused, Unused);
}
