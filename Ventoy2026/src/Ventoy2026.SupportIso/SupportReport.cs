namespace Ventoy2026.SupportIso;

/// <summary>A report as the support service reads it in /api/v1/reports.</summary>
/// <param name="ApplicationName">Name in the catalogue of the service.</param>
/// <param name="ApplicationVersion">Version of Ventoy.</param>
/// <param name="Title">Kind of problem.</param>
/// <param name="UserComment">What the user wrote, with the data of the computer.</param>
internal sealed record SupportReport(string ApplicationName, string ApplicationVersion, string Title, string UserComment)
{
    private const string Application = "Ventoy";

    /// <summary>Joins what the user wrote and the data of the computer.</summary>
    /// <param name="version">Version of Ventoy, or null.</param>
    /// <param name="title">Kind of problem.</param>
    /// <param name="description">What the user wrote.</param>
    /// <param name="contact">Address to answer to. It is optional.</param>
    /// <param name="machine">The computer.</param>
    /// <returns>The report.</returns>
    public static SupportReport Create(string? version, string title, string? description, string? contact, MachineInfo machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        List<string> lines = [];
        if (!string.IsNullOrWhiteSpace(description))
        {
            lines.Add(description.Trim());
        }

        lines.Add($"{machine.Vendor} {machine.Product} | {machine.Firmware} | {machine.MemoryMb} MB");
        if (!string.IsNullOrWhiteSpace(contact))
        {
            lines.Add($"Email: {contact.Trim()}");
        }

        return new SupportReport(Application, version ?? "0.0.0", title, string.Join('\n', lines));
    }
}
