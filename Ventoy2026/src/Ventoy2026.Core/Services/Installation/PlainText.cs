using System.Globalization;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Makes safe to show a text that another program wrote.</summary>
internal static class PlainText
{
    private const int Longest = 200;

    /// <summary>Removes what could change the screen or hide something, and cuts it.</summary>
    /// <param name="text">The text.</param>
    /// <returns>One short line.</returns>
    public static string Clean(string text)
    {
        var letters = text.Select(letter => char.IsWhiteSpace(letter) ? ' ' : letter).Where(IsVisible).Take(Longest);
        return string.Concat(letters).Trim();
    }

    private static bool IsVisible(char letter) =>
        CharUnicodeInfo.GetUnicodeCategory(letter) is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.Surrogate);
}
