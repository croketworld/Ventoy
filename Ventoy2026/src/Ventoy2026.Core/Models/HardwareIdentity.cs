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

    /// <summary>Says whether a drive is the one that was asked for. Without a serial number it is not known.</summary>
    /// <param name="wanted">Identifier that was asked for.</param>
    /// <param name="found">Identifier of the drive.</param>
    /// <returns>Whether both parts are the same.</returns>
    public static bool Matches(string? wanted, string? found) =>
        Clean(wanted) is { } identifier
        && identifier.Contains(Separator, StringComparison.Ordinal)
        && identifier[^1] != Separator
        && identifier == Clean(found);

    private static string CleanSerial(string serial) =>
        string.Concat(serial.Where(character => !char.IsControl(character))).Trim();
}
