namespace Ventoy2026.SupportIso;

/// <summary>What is read from the computer. It has no serial numbers nor addresses.</summary>
/// <param name="Vendor">Maker of the computer.</param>
/// <param name="Product">Model.</param>
/// <param name="Firmware">UEFI or Legacy BIOS.</param>
/// <param name="MemoryMb">Memory in MB.</param>
/// <param name="HasNetwork">Whether there is a wired connection with an IPv4 address.</param>
internal sealed record MachineInfo(string Vendor, string Product, string Firmware, long MemoryMb, bool HasNetwork);
