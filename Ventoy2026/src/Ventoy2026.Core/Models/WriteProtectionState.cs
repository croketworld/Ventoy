namespace Ventoy2026.Core.Models;

/// <summary>What the protections of Windows would do to the installer.</summary>
public enum WriteProtectionState
{
    /// <summary>Nothing stops it.</summary>
    None,

    /// <summary>Controlled folder access only takes note of it.</summary>
    Audit,

    /// <summary>Controlled folder access is on, and the installer is not an allowed app.</summary>
    Blocks,

    /// <summary>It could not be read.</summary>
    Unknown,

    /// <summary>Another antivirus is on. It may do the same, and there is no way to ask it.</summary>
    OtherAntivirus
}
