using Ventoy2026.SupportIso;
using Xunit;

namespace Ventoy2026.Tests.Support;

public sealed class MachineReaderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("ventoy-support-").FullName;

    [Fact]
    public void ReadsTheComputer()
    {
        Write("sys/class/dmi/id/sys_vendor", "Maker\n");
        Write("sys/class/dmi/id/product_name", "Model\n");
        Write("proc/meminfo", "MemTotal:        8388608 kB\nMemFree: 1 kB\n");
        Directory.CreateDirectory(Path.Combine(_root, "sys/firmware/efi"));

        var machine = new MachineReader(_root).Read();

        Assert.Equal(new MachineInfo("Maker", "Model", "UEFI", 8192, machine.HasNetwork), machine);
    }

    [Fact]
    public void WithoutTheFiles_DoesNotFail()
    {
        var reader = new MachineReader(_root);

        var machine = reader.Read();

        Assert.Equal(new MachineInfo("-", "-", "Legacy BIOS", 0, machine.HasNetwork), machine);
        Assert.Null(reader.ReadParameters().VentoyVersion);
    }

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Write(string path, string text)
    {
        var file = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
