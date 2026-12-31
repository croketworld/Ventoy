using Ventoy2026.Core.Localization;

namespace Ventoy2026.WindowTests;

/// <summary>One of the simulated drives and what the window has to say about it.</summary>
/// <param name="Name">What it checks.</param>
/// <param name="Drive">Place of the drive in the list.</param>
/// <param name="Boxes">Answer to each message box, and a text that it has to show.</param>
internal sealed record InstallCase(string Name, int Drive, IReadOnlyList<(Answer Answer, string Text)> Boxes)
{
    /// <summary>Gets all the cases.</summary>
    /// <param name="texts">Texts in the language of the window.</param>
    /// <returns>The cases.</returns>
    public static IReadOnlyList<InstallCase> Create(LocalizationService texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return
        [
            new("The first no stops it", 0, [(Answer.No, texts.T("install.confirm1", "P:"))]),
            new("The second no stops it", 0, [(Answer.Yes, texts.T("install.confirm1", "P:")), (Answer.No, texts.T("install.confirm2", "P:"))]),
            new("Windows would block it", 0, [.. Confirm("P:"), (Answer.Accept, texts.T("protection.blocks"))]),
            new("Nobody knows whether it would be blocked, and no", 1, [.. Confirm("Q:"), (Answer.No, texts.T("protection.unknown")), (Answer.Accept, texts.T("protection.unknown"))]),
            new("Nobody knows whether it would be blocked, and yes", 1, [.. Confirm("Q:"), (Answer.Yes, texts.T("protection.continue")), (Answer.Accept, texts.T("install.success", "Q:"))]),
            new("Another antivirus", 2, [.. Confirm("R:"), (Answer.Yes, texts.T("protection.other_antivirus", "Antivirus de prueba")), (Answer.Accept, texts.T("install.success", "R:"))]),
            new("Drive without a serial number, and no", 3, [.. Confirm("S:"), (Answer.No, "SIMULADO 4")]),
            new("Drive without a serial number, and yes", 3, [.. Confirm("S:"), (Answer.Yes, "SIMULADO 4"), (Answer.Accept, texts.T("install.success", "S:"))]),
            new("Stopped halfway", 4, [.. Confirm("T:"), (Answer.Accept, texts.T("failure.no_partitions"))]),
            new("Drive that cannot be identified", 5, [(Answer.Accept, texts.T("drive.unidentified", "U:"))])
        ];

        IEnumerable<(Answer Answer, string Text)> Confirm(string letter) =>
            [(Answer.Yes, texts.T("install.confirm1", letter)), (Answer.Yes, texts.T("install.confirm2", letter))];
    }
}
