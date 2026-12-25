using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Ventoy2026.SupportIso;

/// <summary>Reads the computer from the files of Linux.</summary>
/// <param name="root">Root folder. The tests use another one.</param>
internal sealed class MachineReader(string root)
{
    /// <summary>Reads the parameters that the boot menu gave to the kernel.</summary>
    /// <returns>The parameters.</returns>
    public KernelParameters ReadParameters() => new(ReadFirstLine("proc/cmdline"));

    /// <summary>Reads the computer.</summary>
    /// <returns>What was found.</returns>
    public MachineInfo Read() => new(
        ReadFirstLine("sys/class/dmi/id/sys_vendor") ?? "-",
        ReadFirstLine("sys/class/dmi/id/product_name") ?? "-",
        Directory.Exists(Path.Combine(root, "sys/firmware/efi")) ? "UEFI" : "Legacy BIOS",
        ReadMemory(),
        HasNetwork());

    private static bool HasNetwork() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(card => card.NetworkInterfaceType != NetworkInterfaceType.Loopback && card.OperationalStatus == OperationalStatus.Up)
        .SelectMany(card => card.GetIPProperties().UnicastAddresses)
        .Any(address => address.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address.Address));

    private long ReadMemory()
    {
        var parts = ReadFirstLine("proc/meminfo")?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts is ["MemTotal:", var kilobytes, ..] && long.TryParse(kilobytes, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value / 1024
            : 0;
    }

    private string? ReadFirstLine(string path)
    {
        try
        {
            var line = File.ReadLines(Path.Combine(root, path)).FirstOrDefault()?.Trim();
            return string.IsNullOrEmpty(line) ? null : line;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Some computers do not give this data.
            return null;
        }
    }
}
