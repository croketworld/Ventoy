using System.Diagnostics.CodeAnalysis;

namespace Ventoy2026.Core.Models;

public enum IsoCategory
{
    Windows,
    LinuxDesktop,
    LinuxServer,
    RescueIT,
    CroketWorld
}

public enum IsoInsertPosition
{
    Bottom,
    Top,
    CustomIndex
}

[SuppressMessage("Design", "CA1054:URI-like parameters should not be strings", Justification = "Catalog DTO stores string URLs; validated via Uri before HTTP download.")]
[SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "Catalog DTO stores string URLs; validated via Uri before HTTP download.")]
public sealed record OfficialIsoEntry(
    string Id,
    string Name,
    string Version,
    IsoCategory Category,
    string Architecture,
    string FileName,
    string OfficialDownloadUrl,
    string ChecksumSha256,
    long EstimatedSizeMb,
    string SuggestedAlias,
    string DefaultFolder,
    string Description,
    bool IsBundledCroketIso = false,
    string ChecksumSourceUrl = "",
    string? UnavailableReason = null
);

public sealed record CatalogDownloadRequest(
    UsbDriveInfo Drive,
    IReadOnlyList<string> OrderedCatalogIds,
    string TargetFolder = "ISO",
    IsoInsertPosition InsertPosition = IsoInsertPosition.Bottom,
    int CustomInsertIndex = 0,
    bool VerifySha256 = true,
    bool DryRun = false
);
