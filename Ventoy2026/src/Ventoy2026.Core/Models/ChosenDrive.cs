using System.Globalization;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Core.Models;

/// <summary>What is known of the drive that the user chose, to write only on that one.</summary>
/// <param name="HardwareId">Identifier of the hardware.</param>
/// <param name="Model">Model. It is needed if the drive does not give both identifiers.</param>
/// <param name="SizeBytes">Size. It is needed if the drive does not give both identifiers.</param>
public sealed record ChosenDrive(string? HardwareId, string? Model = null, long? SizeBytes = null)
{
    /// <summary>Gets a value indicating whether there is enough to look for the drive.</summary>
    public bool IsComplete =>
        HasBothIdentifiers(HardwareId)
        || ((HardwareIdentity.HasUniqueId(HardwareId) || HardwareIdentity.HasSerial(HardwareId)) && Model is not null && SizeBytes is not null);

    /// <summary>Says whether there is a way to know later that a drive is still the same one.</summary>
    /// <param name="drive">Drive that is connected.</param>
    /// <returns>Whether it can be told from the others.</returns>
    public static bool CanIdentify(UsbDriveInfo drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        return new ChosenDrive(drive.HardwareId, drive.Name, drive.SizeBytes).Matches(drive);
    }

    /// <summary>Gives the options of the console that ask for a drive.</summary>
    /// <param name="drive">Chosen drive.</param>
    /// <returns>The options.</returns>
    public static IReadOnlyList<string> GetArguments(UsbDriveInfo drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        string[] identifier = ["--hardware-id", drive.HardwareId ?? string.Empty];
        return HasBothIdentifiers(drive.HardwareId)
            ? identifier
            : [.. identifier, "--hardware-model", drive.Name, "--hardware-size", drive.SizeBytes.ToString(CultureInfo.InvariantCulture)];
    }

    /// <summary>Gives the same options, ready to paste in a shell of Linux.</summary>
    /// <param name="drive">Chosen drive.</param>
    /// <returns>The options, or null if the drive cannot be identified or its data cannot be shown as they are.</returns>
    public static string? GetShellArguments(UsbDriveInfo drive)
    {
        var arguments = GetArguments(drive);
        return CanIdentify(drive) && arguments.All(argument => argument == PlainText.Clean(argument))
            ? string.Join(' ', arguments.Select((argument, index) => index % 2 == 0 ? argument : QuoteForShell(argument)))
            : null;
    }

    /// <summary>
    /// Says whether a drive is the chosen one. The unique identifier and the serial number have to be the same.
    /// If neither of them gives one of the two, the other one, the model and the size have to be the same.
    /// Without a unique identifier it also has to be connected by USB.
    /// </summary>
    /// <param name="found">Drive that is connected.</param>
    /// <returns>Whether it is the chosen one.</returns>
    public bool Matches(UsbDriveInfo found)
    {
        ArgumentNullException.ThrowIfNull(found);
        return IsComplete
            && HardwareIdentity.Clean(HardwareId) == HardwareIdentity.Clean(found.HardwareId)
            && (Model ?? found.Name) == found.Name
            && (SizeBytes ?? found.SizeBytes) == found.SizeBytes
            && (HardwareIdentity.HasUniqueId(found.HardwareId) || found.IsUsb);
    }

    private static bool HasBothIdentifiers(string? hardwareId) =>
        HardwareIdentity.HasUniqueId(hardwareId) && HardwareIdentity.HasSerial(hardwareId);

    // The drive says its own name: between single quotes, the shell does not run anything of it.
    private static string QuoteForShell(string argument) =>
        $"'{argument.Replace("'", @"'\''", StringComparison.Ordinal)}'";
}
