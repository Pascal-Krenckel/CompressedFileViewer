// NPP plugin platform for .Net v0.94.00 by Kasper B. Graversen etc.
using System.Runtime.InteropServices;
using System.Text;

namespace CompressedFileViewer.PluginInfrastructure;

[StructLayout(LayoutKind.Sequential)]
public struct NppData
{
    public nint _nppHandle;
    public nint _scintillaMainHandle;
    public nint _scintillaSecondHandle;
}

public delegate void NppFuncItemDelegate();

[StructLayout(LayoutKind.Sequential)]
public struct ShortcutKey(bool isCtrl, bool isAlt, bool isShift, Keys key)
{
    public byte _isCtrl = Convert.ToByte(isCtrl);
    public byte _isAlt = Convert.ToByte(isAlt);
    public byte _isShift = Convert.ToByte(isShift);
    public byte _key = Convert.ToByte(key);
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public struct FuncItem
{
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
    public string _itemName;
    public NppFuncItemDelegate _pFunc;
    public int _cmdID;
    public bool _init2Check;
    public ShortcutKey _pShKey;
}

public partial class FuncItems : IDisposable
{
    private readonly int _sizeFuncItem;
    private readonly List<nint> _shortCutKeys;
    private bool _disposed = false;

    public FuncItems()
    {
        Items = [];
        _sizeFuncItem = Marshal.SizeOf<FuncItem>();
        _shortCutKeys = [];
    }
#if NET7_0_OR_GREATER
    [LibraryImport("kernel32")]
    private static partial void RtlMoveMemory(nint Destination, nint Source, int Length);
#else
    [DllImport("kernel32")]
    private static extern void RtlMoveMemory(nint Destination, nint Source, int Length);
#endif
    public void Add(FuncItem funcItem)
    {
        int oldSize = Items.Count * _sizeFuncItem;
        Items.Add(funcItem);
        int newSize = Items.Count * _sizeFuncItem;
        nint newPointer = Marshal.AllocHGlobal(newSize);

        if (NativePointer != IntPtr.Zero)
        {
            RtlMoveMemory(newPointer, NativePointer, oldSize);
            Marshal.FreeHGlobal(NativePointer);
        }
        nint ptrPosNewItem = newPointer + oldSize;
        // the native buffer has 64 characters, including the terminating nul
        string itemName = funcItem._itemName.Length > 63 ? funcItem._itemName[..63] : funcItem._itemName;
        byte[] aB = Encoding.Unicode.GetBytes(itemName + "\0");
        Marshal.Copy(aB, 0, ptrPosNewItem, aB.Length);
        ptrPosNewItem = ptrPosNewItem + 128;
        nint p = funcItem._pFunc != null ? Marshal.GetFunctionPointerForDelegate(funcItem._pFunc) : IntPtr.Zero;
        Marshal.WriteIntPtr(ptrPosNewItem, p);
        ptrPosNewItem = ptrPosNewItem + IntPtr.Size;
        Marshal.WriteInt32(ptrPosNewItem, funcItem._cmdID);
        ptrPosNewItem = ptrPosNewItem + 4;
        Marshal.WriteInt32(ptrPosNewItem, Convert.ToInt32(funcItem._init2Check));
        ptrPosNewItem = ptrPosNewItem + 4;
        if (funcItem._pShKey._key != 0)
        {
            nint newShortCutKey = Marshal.AllocHGlobal(4);
            _shortCutKeys.Add(newShortCutKey);
            Marshal.StructureToPtr(funcItem._pShKey, newShortCutKey, false);
            Marshal.WriteIntPtr(ptrPosNewItem, newShortCutKey);
        }
        else
            Marshal.WriteIntPtr(ptrPosNewItem, IntPtr.Zero);

        NativePointer = newPointer;
    }

    public void RefreshItems()
    {
        nint ptrPosItem = NativePointer;
        for (int i = 0; i < Items.Count; i++)
        {
            FuncItem updatedItem = new()
            {
                _itemName = Items[i]._itemName
            };
            ptrPosItem = ptrPosItem + 128;
            updatedItem._pFunc = Items[i]._pFunc;
            ptrPosItem = ptrPosItem + IntPtr.Size;
            updatedItem._cmdID = Marshal.ReadInt32(ptrPosItem);
            ptrPosItem = ptrPosItem + 4;
            updatedItem._init2Check = Items[i]._init2Check;
            ptrPosItem = ptrPosItem + 4;
            updatedItem._pShKey = Items[i]._pShKey;
            ptrPosItem = ptrPosItem + IntPtr.Size;

            Items[i] = updatedItem;
        }
    }

    public nint NativePointer { get; private set; }
    public List<FuncItem> Items { get; }

    public void Dispose()
    {
        if (!_disposed)
        {
            foreach (nint ptr in _shortCutKeys)
                Marshal.FreeHGlobal(ptr);
            if (NativePointer != IntPtr.Zero)
                Marshal.FreeHGlobal(NativePointer);
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
    ~FuncItems()
    {
        Dispose();
    }
}


public enum WinVer
{
    WV_UNKNOWN, WV_WIN32S, WV_95, WV_98, WV_ME, WV_NT, WV_W2K,
    WV_XP, WV_S2003, WV_XPX64, WV_VISTA, WV_WIN7, WV_WIN8, WV_WIN81, WV_WIN10, WV_WIN11
}


[Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1069:Enumerationswerte dürfen nicht dupliziert werden", Justification = "<Ausstehend>")]
public enum DockMgrMsg : uint
{
    IDB_CLOSE_DOWN = 137,
    IDB_CLOSE_UP = 138,
    IDD_CONTAINER_DLG = 139,

    IDC_TAB_CONT = 1027,
    IDC_CLIENT_TAB = 1028,
    IDC_BTN_CAPTION = 1050,

    DMM_MSG = 0x5000,
    DMM_CLOSE = DMM_MSG + 1,
    DMM_DOCK = DMM_MSG + 2,
    DMM_FLOAT = DMM_MSG + 3,
    DMM_DOCKALL = DMM_MSG + 4,
    DMM_FLOATALL = DMM_MSG + 5,
    DMM_MOVE = DMM_MSG + 6,
    DMM_UPDATEDISPINFO = DMM_MSG + 7,
    DMM_GETIMAGELIST = DMM_MSG + 8,
    DMM_GETICONPOS = DMM_MSG + 9,
    DMM_DROPDATA = DMM_MSG + 10,
    DMM_MOVE_SPLITTER = DMM_MSG + 11,
    DMM_CANCEL_MOVE = DMM_MSG + 12,
    DMM_LBUTTONUP = DMM_MSG + 13,

    DMN_FIRST = 1050,
    DMN_CLOSE = DMN_FIRST + 1,
    //nmhdr.Code = DWORD(DMN_CLOSE, 0));
    //nmhdr.hwndFrom = hwndNpp;
    //nmhdr.IdFrom = ctrlIdNpp;

    DMN_DOCK = DMN_FIRST + 2,
    DMN_FLOAT = DMN_FIRST + 3
    //nmhdr.Code = DWORD(DMN_XXX, int newContainer);
    //nmhdr.hwndFrom = hwndNpp;
    //nmhdr.IdFrom = ctrlIdNpp;
}

[StructLayout(LayoutKind.Sequential)]
public struct ToolbarIcons
{
    public nint hToolbarBmp;
    public nint hToolbarIcon;
    public nint hToolbarIconDarkMode;
}

/// <summary>Payload of <see cref="NppMsg.NPPM_MSGTOPLUGIN"/>. A receiving plugin gets it as lParam of messageProc.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct CommunicationInfo
{
    /// <summary>Message id, defined by the receiving plugin.</summary>
    public int internalMsg;
    /// <summary>const TCHAR*: file name of the calling plugin, including ".dll".</summary>
    public nint srcModuleName;
    /// <summary>void*: data defined by the receiving plugin.</summary>
    public nint info;
}

/// <summary>Parameter of <see cref="NppMsg.NPPM_SAVESESSION"/>.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct SessionInfo
{
    /// <summary>TCHAR*: full path of the session file.</summary>
    public nint sessionFilePathName;
    /// <summary>Number of entries in <see cref="files"/>.</summary>
    public int nbFile;
    /// <summary>TCHAR**: full paths of the files in the session.</summary>
    public nint files;
}

/// <summary>
/// Colors of the Notepad++ dark mode, see <see cref="NppMsg.NPPM_GETDARKMODECOLORS"/>.
/// All values are COLORREFs (0x00bbggrr), use <see cref="Colour(int)"/> to split them.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct DarkModeColors
{
    public int Background;
    public int SofterBackground;
    public int HotBackground;
    public int PureBackground;
    public int ErrorBackground;
    public int Text;
    public int DarkerText;
    public int DisabledText;
    public int LinkText;
    public int Edge;
    public int HotEdge;
    public int DisabledEdge;
}
