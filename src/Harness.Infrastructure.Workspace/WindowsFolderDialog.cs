using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Harness.Infrastructure.Workspace;

[SupportedOSPlatform("windows")]
internal static class WindowsFolderDialog
{
    private const int Cancelled = unchecked((int)0x800704C7);
    private const uint PickFolders = 0x20, ForceFileSystem = 0x40, PathMustExist = 0x800, NoRecent = 0x2000000;

    public static string? Show(CancellationToken ct)
    {
        var dialog = (IOpenDialog)new FileOpenDialog();
        try
        {
            dialog.GetOptions(out var options);
            dialog.SetOptions(options | PickFolders | ForceFileSystem | PathMustExist | NoRecent);
            dialog.SetTitle("Choose a project folder for Harness");
            dialog.SetOkButtonLabel("Select folder");
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var roots = LocalWorkspace.RepositoryRoots(home);
            var initial = roots.FirstOrDefault(p => Directory.EnumerateDirectories(p).Any()) ?? roots.FirstOrDefault();
            if (initial != null && SHCreateItemFromParsingName(initial, 0, typeof(IShellItem).GUID, out var folder) >= 0)
            {
                try { dialog.SetFolder(folder); }
                finally { Marshal.ReleaseComObject(folder); }
            }
            // Keep cancellation independent of the shell's COM message filter. The STA belongs
            // exclusively to this picker. Repeat while opening in case the window is not visible yet.
            var thread = GetCurrentThreadId();
            using var cancel = new Timer(_ =>
            {
                if (!ct.IsCancellationRequested) return;
                EnumThreadWindows(thread, (window, _) =>
                {
                    if (IsWindowVisible(window)) PostMessage(window, 0x0010, 0, 0); // WM_CLOSE
                    return true;
                }, 0);
            }, null, 200, 200);
            ct.ThrowIfCancellationRequested();
            var hr = dialog.Show(0);
            if (hr == Cancelled) return null;
            Marshal.ThrowExceptionForHR(hr);
            dialog.GetResult(out var selected);
            try
            {
                selected.GetDisplayName(0x80058000, out var path); // SIGDN_FILESYSPATH
                return path;
            }
            finally { Marshal.ReleaseComObject(selected); }
        }
        finally { Marshal.ReleaseComObject(dialog); }
    }

    private delegate bool WindowCallback(nint hwnd, nint data);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool EnumThreadWindows(uint thread, WindowCallback callback, nint data);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint hwnd);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(nint hwnd, uint message, nuint wParam, nint lParam);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHCreateItemFromParsingName(string path, nint context, in Guid iid, out IShellItem item);

    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    private class FileOpenDialog { }

    // Keep unused methods in native vtable order through IFileDialog.Close.
    [ComImport, Guid("D57C7288-D4AD-4768-BE02-9D969532D960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IOpenDialog
    {
        [PreserveSig] int Show(nint owner);
        void SetFileTypes();
        void SetFileTypeIndex();
        void GetFileTypeIndex();
        void Advise();
        void Unadvise();
        void SetOptions(uint flags);
        void GetOptions(out uint flags);
        void SetDefaultFolder();
        void SetFolder(IShellItem folder);
        void GetFolder();
        void GetCurrentSelection();
        void SetFileName();
        void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void SetFileNameLabel();
        void GetResult(out IShellItem item);
        void AddPlace();
        void SetDefaultExtension();
        void Close(int hr);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler();
        void GetParent();
        void GetDisplayName(uint format, [MarshalAs(UnmanagedType.LPWStr)] out string path);
    }
}
