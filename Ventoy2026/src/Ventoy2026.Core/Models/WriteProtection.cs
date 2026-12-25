namespace Ventoy2026.Core.Models;

/// <summary>Whether something in the system can stop the installer in the middle.</summary>
/// <param name="State">What it would do.</param>
/// <param name="Product">Name of the other antivirus.</param>
public sealed record WriteProtection(WriteProtectionState State, string? Product = null);
