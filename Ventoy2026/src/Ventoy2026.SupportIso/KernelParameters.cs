namespace Ventoy2026.SupportIso;

/// <summary>Parameters that the boot menu gives to the kernel, such as ventoy_ver=1.1.19.</summary>
/// <param name="commandLine">Command line of the kernel.</param>
internal sealed class KernelParameters(string? commandLine)
{
    /// <summary>Gets the version of Ventoy, or null.</summary>
    public string? VentoyVersion => Find("ventoy_ver");

    /// <summary>Gets a value indicating whether the menu was in Spanish.</summary>
    public bool IsSpanish => Find("croket_lang")?.StartsWith("es", StringComparison.OrdinalIgnoreCase) == true;

    private string? Find(string name)
    {
        var prefix = name + "=";
        var value = commandLine?
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(part => part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))?[prefix.Length..];
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
