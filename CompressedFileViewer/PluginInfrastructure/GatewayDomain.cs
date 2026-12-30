// NPP plugin platform for .Net v0.94.00 by Kasper B. Graversen etc.
using System.Runtime.InteropServices;

namespace CompressedFileViewer.PluginInfrastructure;

/// <summary>
/// Colours are set using the RGB format (Red, Green, Blue). The intensity of each colour is set in the range 0 to 255.
/// If you have three such intensities, they are combined as: red | (green &lt;&lt; 8) | (blue &lt;&lt; 16).
/// If you set all intensities to 255, the colour is white. If you set all intensities to 0, the colour is black.
/// When you set a colour, you are making a request. What you will get depends on the capabilities of the system and the current screen mode.
/// </summary>
public class Colour
{
    public readonly int Red, Green, Blue;

    public Colour(int rgb)
    {
        Red = rgb & 0xFF;
        Green = (rgb >> 8) & 0xFF;
        Blue = (rgb >> 16) & 0xFF;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="red">a number 0-255</param>
    /// <param name="green">a number 0-255</param>
    /// <param name="blue">a number 0-255</param>
    public Colour(int red, int green, int blue)
    {
        if (red is > 255 or < 0)
            throw new ArgumentOutOfRangeException(nameof(red), "must be 0-255");
        if (green is > 255 or < 0)
            throw new ArgumentOutOfRangeException(nameof(green), "must be 0-255");
        if (blue is > 255 or < 0)
            throw new ArgumentOutOfRangeException(nameof(blue), "must be 0-255");
        Red = red;
        Green = green;
        Blue = blue;
    }

    public int Value => Red + (Green << 8) + (Blue << 16);
}

/// <summary>
/// Positions within the Scintilla document refer to a character or the gap before that character.
/// The first character in a document is 0, the second 1 and so on. If a document contains nLen characters, the last character is numbered nLen-1. The caret exists between character positions and can be located from before the first character (0) to after the last character (nLen).
///
/// There are places where the caret can not go where two character bytes make up one character.
/// This occurs when a DBCS character from a language like Japanese is included in the document or when line ends are marked with the CP/M
/// standard of a carriage return followed by a line feed.The INVALID_POSITION constant(-1) represents an invalid position within the document.
///
/// All lines of text in Scintilla are the same height, and this height is calculated from the largest font in any current style.This restriction
/// is for performance; if lines differed in height then calculations involving positioning of text would require the text to be styled first.
///
/// If you use messages, there is nothing to stop you setting a position that is in the middle of a CRLF pair, or in the middle of a 2 byte character.
/// However, keyboard commands will not move the caret into such positions.
/// </summary>
public class Position(int pos) : IEquatable<Position>
{
    public int Value { get; } = pos;

    public static Position operator +(Position a, Position b) => new(a.Value + b.Value);

    public static Position operator -(Position a, Position b) => new(a.Value - b.Value);

    public static bool operator ==(Position a, Position b)
    {
        if (ReferenceEquals(a, b))
            return true;
        return a is not null && b is not null && a.Value == b.Value;
    }

    public static bool operator !=(Position a, Position b) => !(a == b);

    public static bool operator >(Position a, Position b) => a.Value > b.Value;

    public static bool operator <(Position a, Position b) => a.Value < b.Value;

    public static Position Min(Position a, Position b) => a < b ? a : b;

    public static Position Max(Position a, Position b) => a > b ? a : b;

    public override string ToString() => "Position: " + Value;

    public bool Equals(Position? other) => other is not null && (ReferenceEquals(this, other) || Value == other.Value);

    public override bool Equals(object? obj)
    {
        if (obj is null)
            return false;
        return ReferenceEquals(this, obj) || obj.GetType() == GetType() && Equals((Position)obj);
    }

    public override int GetHashCode() => Value;
}

/// <summary>
/// Class containing key and modifiers
///
/// The key code is a visible or control character or a key from the SCK_* enumeration, which contains:
/// SCK_ADD, SCK_BACK, SCK_DELETE, SCK_DIVIDE, SCK_DOWN, SCK_END, SCK_ESCAPE, SCK_HOME, SCK_INSERT, SCK_LEFT, SCK_MENU, SCK_NEXT(Page Down), SCK_PRIOR(Page Up), S
/// CK_RETURN, SCK_RIGHT, SCK_RWIN, SCK_SUBTRACT, SCK_TAB, SCK_UP, and SCK_WIN.
///
/// The modifiers are a combination of zero or more of SCMOD_ALT, SCMOD_CTRL, SCMOD_SHIFT, SCMOD_META, and SCMOD_SUPER.
/// On OS X, the Command key is mapped to SCMOD_CTRL and the Control key to SCMOD_META.SCMOD_SUPER is only available on GTK+ which is commonly the Windows key.
/// If you are building a table, you might want to use SCMOD_NORM, which has the value 0, to mean no modifiers.
/// </summary>
/// <remarks>
/// The key code is a visible or control character or a key from the SCK_* enumeration, which contains:
/// SCK_ADD, SCK_BACK, SCK_DELETE, SCK_DIVIDE, SCK_DOWN, SCK_END, SCK_ESCAPE, SCK_HOME, SCK_INSERT, SCK_LEFT, SCK_MENU, SCK_NEXT(Page Down), SCK_PRIOR(Page Up),
/// SCK_RETURN, SCK_RIGHT, SCK_RWIN, SCK_SUBTRACT, SCK_TAB, SCK_UP, and SCK_WIN.
///
/// The modifiers are a combination of zero or more of SCMOD_ALT, SCMOD_CTRL, SCMOD_SHIFT, SCMOD_META, and SCMOD_SUPER.
/// On OS X, the Command key is mapped to SCMOD_CTRL and the Control key to SCMOD_META.SCMOD_SUPER is only available on GTK+ which is commonly the Windows key.
/// If you are building a table, you might want to use SCMOD_NORM, which has the value 0, to mean no modifiers.
/// </remarks>
public class KeyModifier(SciMsg SCK_KeyCode, SciMsg SCMOD_modifier)
{
    private readonly int value = (int)SCK_KeyCode | ((int)SCMOD_modifier << 16);

    public int Value => value;
}

[StructLayout(LayoutKind.Sequential)]
public struct CharacterRange(int cpmin, int cpmax)
{
    public int cpMin = cpmin;
    public int cpMax = cpmax;
}

public class Cells(char[] charactersAndStyles)
{
    public char[] Value { get; } = charactersAndStyles;
}

public class TextRange : IDisposable
{
    private Sci_TextRange _sciTextRange;
    private nint _ptrSciTextRange;
    private bool _disposed = false;

    public TextRange(CharacterRange chrRange, int stringCapacity)
    {
        _sciTextRange.cpMin = chrRange.cpMin;
        _sciTextRange.cpMax = chrRange.cpMax;
        _sciTextRange.lpstrText = Marshal.AllocHGlobal(stringCapacity);
    }
    public TextRange(int cpmin, int cpmax, int stringCapacity)
    {
        _sciTextRange.cpMin = cpmin;
        _sciTextRange.cpMax = cpmax;
        _sciTextRange.lpstrText = Marshal.AllocHGlobal(stringCapacity);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Sci_TextRange
    {
        // pointer sized in Scintilla, in contrast to CharacterRange
        public nint cpMin;
        public nint cpMax;
        public nint lpstrText;
    }

    public nint NativePointer { get { InitNativeStruct(); return _ptrSciTextRange; } }

    public string Text { get { ReadNativeStruct(); return Marshal.PtrToStringUTF8(_sciTextRange.lpstrText)!; } }

    public CharacterRange Range { get { ReadNativeStruct(); return new CharacterRange((int)_sciTextRange.cpMin, (int)_sciTextRange.cpMax); } set { _sciTextRange.cpMin = value.cpMin; _sciTextRange.cpMax = value.cpMax; InitNativeStruct(); } }

    private void InitNativeStruct()
    {
        if (_ptrSciTextRange == IntPtr.Zero)
            _ptrSciTextRange = Marshal.AllocHGlobal(Marshal.SizeOf<Sci_TextRange>());
        Marshal.StructureToPtr(_sciTextRange, _ptrSciTextRange, false);
    }

    private void ReadNativeStruct()
    {
        if (_ptrSciTextRange != IntPtr.Zero)
            _sciTextRange = Marshal.PtrToStructure<Sci_TextRange>(_ptrSciTextRange)!;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_sciTextRange.lpstrText != IntPtr.Zero)
                Marshal.FreeHGlobal(_sciTextRange.lpstrText);
            if (_ptrSciTextRange != IntPtr.Zero)
                Marshal.FreeHGlobal(_ptrSciTextRange);
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }

    ~TextRange()
    {
        Dispose();
    }
}


/* ++Autogenerated -- start of section automatically generated from Scintilla.iface */
/* --Autogenerated -- end of section automatically generated from Scintilla.iface */
