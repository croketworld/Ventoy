using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace Ventoy2026.WindowTests;

/// <summary>What Windows needs to read and answer a message box.</summary>
internal static unsafe partial class NativeMethods
{
    public delegate bool WindowVisitor(nint window, nint state);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool EnumThreadWindows(uint thread, WindowVisitor visitor, nint state);

    [LibraryImport("kernel32.dll")]
    public static partial uint GetCurrentThreadId();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    public static partial nint GetDlgItem(nint dialog, int id);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool PostMessage(nint window, uint message, nint wide, nint @long);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW")]
    private static partial int GetClassName(nint window, char* text, int size);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW")]
    private static partial int GetWindowText(nint window, char* text, int size);

    public static string ReadClass(nint window)
    {
        var text = stackalloc char[64];
        return new string(text, 0, GetClassName(window, text, 64));
    }

    public static string ReadText(nint window)
    {
        var text = stackalloc char[4096];
        return new string(text, 0, GetWindowText(window, text, 4096));
    }
}
