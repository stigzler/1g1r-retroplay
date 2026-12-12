using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace _1g1r_retroplay.Core.GamebaseST.Output;

/// <summary>
/// Creates NTFS hard links. .NET has no managed API for this, so the Win32 call is bound directly.
/// </summary>
/// <remarks>
/// <see cref="DllImportAttribute"/> is used rather than <see cref="LibraryImportAttribute"/> because the
/// source generator it needs requires <c>AllowUnsafeBlocks</c>, which the Core project does not enable.
/// </remarks>
internal static class HardLink
{
    private const int ErrorAlreadyExists = 183;

    public static bool IsSupported => OperatingSystem.IsWindows();

    [SupportedOSPlatform("windows")]
    public static void Create(string linkPath, string existingPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(linkPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(existingPath);

        if (!CreateHardLinkW(linkPath, existingPath, IntPtr.Zero))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == ErrorAlreadyExists)
            {
                return;
            }

            throw new IOException(
                $"Could not create a hard link from '{existingPath}' to '{linkPath}'.",
                new Win32Exception(error));
        }
    }

    [DllImport("Kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string linkFileName, string existingFileName, IntPtr securityAttributes);
}