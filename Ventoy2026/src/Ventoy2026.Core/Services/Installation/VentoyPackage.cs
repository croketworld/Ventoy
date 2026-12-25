using System.Runtime.InteropServices;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>A folder with a release of Ventoy, which does the real writing.</summary>
/// <param name="folder">The folder.</param>
/// <param name="menu">Boot menu that the release must have.</param>
public sealed class VentoyPackage(string folder, BootMenu menu = BootMenu.Official)
{
    // INSTALL/ventoy_pack.sh writes it. It tells our boot menu from the official one.
    private static readonly string CroketMark = Path.Combine("ventoy", "croketworld");

    private static readonly string[] BootFiles =
    [
        Path.Combine("boot", "boot.img"),
        Path.Combine("boot", "core.img.xz"),
        Path.Combine("ventoy", "ventoy.disk.img.xz"),
        Path.Combine("ventoy", "version")
    ];

    /// <summary>Gets the folder.</summary>
    public string Folder => folder;

    /// <summary>Gets the boot menu.</summary>
    public BootMenu Menu => menu;

    /// <summary>Gets the script for Linux.</summary>
    public string LinuxScript => Path.Combine(folder, "Ventoy2Disk.sh");

    /// <summary>Gets the first file that is missing, or null. The source folder INSTALL has no boot files.</summary>
    public string? MissingFile =>
        BootFiles.Concat(menu == BootMenu.CroketWorld ? [CroketMark] : []).FirstOrDefault(file => !File.Exists(Path.Combine(folder, file)));

    /// <summary>Looks for the package in the usual places.</summary>
    /// <param name="configured">Value of VENTOY_HOME. If there is one, no other place is used.</param>
    /// <param name="programFolder">Folder of this program.</param>
    /// <param name="menu">Boot menu that is wanted.</param>
    /// <returns>The package. It may be incomplete.</returns>
    public static VentoyPackage Find(string? configured, string programFolder, BootMenu menu = BootMenu.Official)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return new VentoyPackage(Path.GetFullPath(configured), menu);
        }

        // The current folder is not used: it could hold a program of somebody else.
        return new VentoyPackage(Path.Combine(programFolder, menu == BootMenu.CroketWorld ? "INSTALL-CroketWorld" : "INSTALL"), menu);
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
