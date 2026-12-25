namespace Ventoy2026.Core.Models;

/// <summary>
/// Identifier of a drive, as "unique identifier|serial number". Some drives end their serial number with
/// characters that cannot be seen or typed, so they are left out. The unique identifier is never changed.
/// </summary>
public static class HardwareIdentity
{
    private const char Separator = '|';

    /// <summary>Leaves the serial number as it can be read and typed.</summary>
    /// <param name="hardwareId">Identifier as the system gives it.</param>
    /// <returns>The identifier, or null if there is none.</returns>
    public static string? Clean(string? hardwareId)
    {
        if (hardwareId is null || hardwareId.LastIndexOf(Separator, StringComparison.Ordinal) is not (>= 0 and var position))
        {
            return hardwareId;
        }

        return hardwareId[..(position + 1)] + CleanSerial(hardwareId[(position + 1)..]);
    }

    /// <summary>Says whether the drive gives its unique identifier.</summary>
    /// <param name="hardwareId">Identifier of the drive.</param>
    /// <returns>Whether it is there.</returns>
    public static bool HasUniqueId(string? hardwareId) =>
        hardwareId?.LastIndexOf(Separator, StringComparison.Ordinal) is > 0 and var position
        && !string.IsNullOrWhiteSpace(hardwareId[..position]);

    /// <summary>Says whether the drive gives a serial number that can be read.</summary>
    /// <param name="hardwareId">Identifier of the drive.</param>
    /// <returns>Whether it is there.</returns>
    public static bool HasSerial(string? hardwareId) =>
        Clean(hardwareId) is { Length: > 0 } identifier
        && identifier.Contains(Separator, StringComparison.Ordinal)
        && identifier[^1] != Separator;

    private static string CleanSerial(string serial) =>
        string.Concat(serial.Where(character => !char.IsControl(character))).Trim();
}
