using System.Text.RegularExpressions;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>What the installers accept. A wrong value would stop the installation halfway, or change its meaning.</summary>
internal static partial class UnattendedRules
{
    /// <summary>Finds a value that the installer would not accept.</summary>
    /// <param name="profile">Values.</param>
    /// <returns>Key of the message, or null if everything is right.</returns>
    public static string? FindProblem(UnattendedProfile profile)
    {
        var isWindows = IsWindows(profile);
        (bool IsValid, string Key)[] checks =
        [
            (HostName().IsMatch(profile.ComputerName) && (!isWindows || profile.ComputerName.Length <= 15), "unattended.invalid.host"),
            ((isWindows ? WindowsUser() : LinuxUser()).IsMatch(profile.Username), "unattended.invalid.user"),
            (!profile.Password.Any(char.IsControl), "unattended.invalid.password"),
            (Locale().IsMatch(profile.Locale), "unattended.invalid.locale"),
            (Keyboard().IsMatch(profile.KeyboardLayout), "unattended.invalid.keyboard"),
            (TimeZoneInfo.TryFindSystemTimeZoneById(profile.TimeZone, out _), "unattended.invalid.timezone")
        ];
        return checks.FirstOrDefault(check => !check.IsValid).Key;
    }

    /// <summary>Says whether the system is Windows.</summary>
    /// <param name="profile">Values.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsWindows(UnattendedProfile profile) =>
        profile.OsFamily is UnattendedOsFamily.Windows10 or UnattendedOsFamily.Windows11;

    /// <summary>Gives the time zone with the name that Linux uses.</summary>
    /// <param name="profile">Values.</param>
    /// <returns>The name.</returns>
    public static string GetLinuxTimeZone(UnattendedProfile profile) =>
        TimeZoneInfo.TryConvertWindowsIdToIanaId(profile.TimeZone, profile.Locale[^2..].ToUpperInvariant(), out var name) ? name : profile.TimeZone;

    /// <summary>Gives the time zone with the name that Windows uses.</summary>
    /// <param name="profile">Values.</param>
    /// <returns>The name.</returns>
    public static string GetWindowsTimeZone(UnattendedProfile profile) =>
        TimeZoneInfo.TryConvertIanaIdToWindowsId(profile.TimeZone, out var name) ? name : profile.TimeZone;

    /// <summary>Gives the keyboard with the name that Windows uses.</summary>
    /// <param name="profile">Values.</param>
    /// <returns>The name, or the language if the keyboard is not a known one.</returns>
    public static string GetWindowsKeyboard(UnattendedProfile profile) => profile.KeyboardLayout switch
    {
        "es" => "es-ES",
        "gb" or "uk" => "en-GB",
        "us" => "en-US",
        "fr" => "fr-FR",
        "de" => "de-DE",
        "it" => "it-IT",
        "pt" => "pt-PT",
        "br" => "pt-BR",
        _ => profile.Locale
    };

    [GeneratedRegex(@"^[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?\z")]
    private static partial Regex HostName();

    [GeneratedRegex(@"^[a-z_][a-z0-9_-]{0,31}\z")]
    private static partial Regex LinuxUser();

    [GeneratedRegex(@"^(?![ .]+\z)[^""/\\\[\]:;|=,+*?<>@\p{C}]{1,20}\z")]
    private static partial Regex WindowsUser();

    [GeneratedRegex(@"^[A-Za-z]{2,3}-[A-Za-z]{2}\z")]
    private static partial Regex Locale();

    [GeneratedRegex(@"^[a-z0-9_-]{2,20}\z")]
    private static partial Regex Keyboard();
}
