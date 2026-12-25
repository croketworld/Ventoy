using System.Runtime.CompilerServices;
using Xunit;

namespace Ventoy2026.Tests.Support;

/// <summary>Checks that the pieces of F8, which are in several files, name each other well.</summary>
public sealed class BootMenuTests
{
    private const string Image = "/ventoy/croket-support.iso";

    [Fact]
    public void F8_IsBoundExportedAndOpensTheImage()
    {
        var menu = Read("INSTALL/grub/grub.cfg");

        Assert.Contains("VTOY_COMM_HOTKEY(\"VTOY_F8_CMD\")", Read("GRUB2/MOD_SRC/grub-2.04/grub-core/normal/menu.c"), StringComparison.Ordinal);
        Assert.Contains("set VTOY_F8_CMD=\"ventoy_croket_support\"", menu, StringComparison.Ordinal);
        Assert.Contains("export VTOY_F8_CMD", menu, StringComparison.Ordinal);
        Assert.Contains("function ventoy_croket_support {", menu, StringComparison.Ordinal);
        Assert.Contains($"$vtoy_iso_part{Image}", menu, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/boot/vmlinuz")]
    [InlineData("/boot/initrd.img")]
    public void TheMenuAndTheImage_UseTheSamePaths(string path)
    {
        Assert.Contains($"(croket_sup){path}", Read("INSTALL/grub/grub.cfg"), StringComparison.Ordinal);
        Assert.Contains($"$iso{path}\"", Read("Ventoy2026/iso-builders/support/make-iso.sh"), StringComparison.Ordinal);
        Assert.Contains(path, Read("Ventoy2026/iso-builders/support/grub.cfg"), StringComparison.Ordinal);
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(GetRoot(), path));

    private static string GetRoot([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", "..", ".."));
}
