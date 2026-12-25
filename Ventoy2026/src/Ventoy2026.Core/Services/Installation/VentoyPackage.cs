using System.Runtime.InteropServices;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>A folder with the official release of Ventoy, which does the real writing.</summary>
/// <param name="folder">The folder.</param>
public sealed class VentoyPackage(string folder)
{
    private static readonly string[] BootFiles =
    [
        Path.Combine("boot", "boot.img"),
        Path.Combine("boot", "core.img.xz"),
        Path.Combine("ventoy", "ventoy.disk.img.xz"),
        Path.Combine("ventoy", "version")
    ];

    /// <summary>Gets the folder.</summary>
    public string Folder => folder;

    /// <summary>Gets the script for Linux.</summary>
    public string LinuxScript => Path.Combine(folder, "Ventoy2Disk.sh");

    /// <summary>Gets the first file that is missing, or null. The source folder INSTALL has no boot files.</summary>
    public string? MissingFile => BootFiles.FirstOrDefault(file => !File.Exists(Path.Combine(folder, file)));

    /// <summary>Looks for the package in the usual places.</summary>
    /// <param name="configured">Value of VENTOY_HOME. If there is one, no other place is used.</param>
    /// <param name="programFolder">Folder of this program.</param>
    /// <returns>The package. It may be incomplete.</returns>
    public static VentoyPackage Find(string? configured, string programFolder)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return new VentoyPackage(Path.GetFullPath(configured));
        }

        // The current folder is not used: it could hold a program of somebody else.
        return new VentoyPackage(Path.Combine(programFolder, "INSTALL"));
    }

    /// <summary>Gives the installer for Windows that fits the processor.</summary>
    /// <param name="architecture">Architecture of the system.</param>
    /// <returns>The file, or null if there is none.</returns>
    public string? FindWindowsInstaller(Architecture architecture)
    {
        var name = architecture switch
        {
            Architecture.Arm64 => "Ventoy2Disk_ARM64.exe",
            Architecture.Arm => "Ventoy2Disk_ARM.exe",
            Architecture.X64 => "Ventoy2Disk_X64.exe",
            _ => "Ventoy2Disk.exe"
        };

        // The official package keeps the other architectures in altexe.
        string[] candidates = [Path.Combine(folder, name), Path.Combine(folder, "altexe", name), Path.Combine(folder, "Ventoy2Disk.exe")];
        return candidates.FirstOrDefault(File.Exists);
    }
}
