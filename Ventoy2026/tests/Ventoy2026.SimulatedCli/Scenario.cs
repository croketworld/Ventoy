using Ventoy2026.Core.Models;

namespace Ventoy2026.SimulatedCli;

/// <summary>What happens with one of the drives that do not exist.</summary>
/// <param name="Drive">The drive.</param>
/// <param name="Protection">Protection of Windows.</param>
/// <param name="Fails">Whether the installer fails after deleting the partitions.</param>
internal sealed record Scenario(UsbDriveInfo Drive, WriteProtection Protection, bool Fails = false)
{
    /// <summary>Gets all of them. The window shows them in this order.</summary>
    public static IReadOnlyList<Scenario> All { get; } =
    [
        new(CreateDrive(1, "P:", "U1|S1"), new WriteProtection(WriteProtectionState.Blocks)),
        new(CreateDrive(2, "Q:", "U2|S2"), new WriteProtection(WriteProtectionState.Unknown)),
        new(CreateDrive(3, "R:", "U3|S3"), new WriteProtection(WriteProtectionState.OtherAntivirus, "Antivirus de prueba")),
        new(CreateDrive(4, "S:", "U4|"), new WriteProtection(WriteProtectionState.None)),
        new(CreateDrive(5, "T:", "U5|S5"), new WriteProtection(WriteProtectionState.None), Fails: true),
        new(CreateDrive(6, "U:", "|"), new WriteProtection(WriteProtectionState.None))
    ];

    private static UsbDriveInfo CreateDrive(int number, string letter, string hardwareId) => new()
    {
        DevicePath = $"simulado-{number}",
        PhysicalDriveNumber = 900 + number,
        IsUsb = true,
        HardwareId = hardwareId,
        DriveLetterOrMount = letter,
        Name = $"SIMULADO {number}",
        SizeBytes = 8L << 30
    };
}
