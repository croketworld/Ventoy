using System.Globalization;

namespace Ventoy2026.Core.Models;

/// <summary>What is known of the drive that the user chose, to write only on that one.</summary>
/// <param name="HardwareId">Identifier of the hardware.</param>
/// <param name="Model">Model. It is needed if the drive gives no serial number.</param>
/// <param name="SizeBytes">Size. It is needed if the drive gives no serial number.</param>
public sealed record ChosenDrive(string? HardwareId, string? Model = null, long? SizeBytes = null)
{
    /// <summary>Gets a value indicating whether there is enough to look for the drive.</summary>
    public bool IsComplete =>
        HardwareIdentity.HasUniqueId(HardwareId)
        && (HardwareIdentity.HasSerial(HardwareId) || (Model is not null && SizeBytes is not null));

    /// <summary>Gives the options of the console that ask for a drive.</summary>
    /// <param name="drive">Chosen drive.</param>
    /// <returns>The options.</returns>
    public static IReadOnlyList<string> GetArguments(UsbDriveInfo drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        string[] identifier = ["--hardware-id", drive.HardwareId ?? string.Empty];
        return HardwareIdentity.HasSerial(drive.HardwareId)
            ? identifier
            : [.. identifier, "--hardware-model", drive.Name, "--hardware-size", drive.SizeBytes.ToString(CultureInfo.InvariantCulture)];
    }

    /// <summary>
    /// Says whether a drive is the chosen one. The unique identifier and the serial number have to be the same.
    /// If neither of them gives a serial number, the model and the size have to be the same too.
    /// </summary>
    /// <param name="found">Drive that is connected.</param>
    /// <returns>Whether it is the chosen one.</returns>
    public bool Matches(UsbDriveInfo found)
    {
        ArgumentNullException.ThrowIfNull(found);
        return IsComplete
            && HardwareIdentity.Clean(HardwareId) == HardwareIdentity.Clean(found.HardwareId)
            && (Model ?? found.Name) == found.Name
            && (SizeBytes ?? found.SizeBytes) == found.SizeBytes;
    }
}
