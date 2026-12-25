using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.SimulatedCli;

/// <summary>Joins the real rules of the installation with a system that does not exist.</summary>
internal static class SimulatedBackend
{
    private static readonly string[] PackageFiles =
        ["boot/boot.img", "boot/core.img.xz", "ventoy/ventoy.disk.img.xz", "ventoy/version", "Ventoy2Disk.exe"];

    /// <summary>Creates it, with a package of empty files in the temporary folder.</summary>
    /// <param name="texts">Texts.</param>
    /// <param name="letter">Drive that the user chose.</param>
    /// <returns>The backend.</returns>
    public static ExistingVentoyBackend Create(LocalizationService texts, string? letter)
    {
        var scenario = Scenario.All.FirstOrDefault(item => item.Drive.DriveLetterOrMount == letter) ?? Scenario.All[0];
        var folder = Path.Combine(Path.GetTempPath(), "ventoy2026-simulado");
        foreach (var file in PackageFiles)
        {
            var path = Path.Combine(folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }

        return new ExistingVentoyBackend(
            texts,
            new SimulatedDetector(),
            new SimulatedInstaller(folder, scenario.Fails),
            new VentoyPackage(folder),
            isWindows: true,
            _ => true,
            new SimulatedProtection(scenario.Protection));
    }
}
