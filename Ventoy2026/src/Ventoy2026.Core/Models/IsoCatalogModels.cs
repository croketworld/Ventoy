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
    bool IsBundledCroketIso = false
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
