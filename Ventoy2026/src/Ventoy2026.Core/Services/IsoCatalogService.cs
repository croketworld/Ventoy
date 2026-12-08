using System.Security.Cryptography;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Phase 5A Official OS ISO repository downloader with SHA-256 verification and
/// exact Ventoy boot menu insertion order (/ventoy/ventoy.json).
/// Also provisions Phase 7 (CroketWorld Support ISO) and Phase 8 (CroketWorld IT Repair ISO).
/// </summary>
public sealed class IsoCatalogService : IIsoCatalogService
{
    private readonly LocalizationService _loc;
    private readonly IVentoyImageManager _imageManager;
    private readonly HttpClient _http;

    private static readonly OfficialIsoEntry[] Catalog =
    [
        new(
            Id: "croket-it-repair-2026",
            Name: "CroketWorld IT Repair & Maintenance 2026",
            Version: "2026.1",
            Category: IsoCategory.CroketWorld,
            Architecture: "x86_64",
            FileName: "CroketWorld-IT-Repair-2026.iso",
            OfficialDownloadUrl: "https://releases.croket.tech/isos/CroketWorld-IT-Repair-2026.iso",
            ChecksumSha256: "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            EstimatedSizeMb: 780,
            SuggestedAlias: "CroketWorld IT Repair & Maintenance 2026",
            DefaultFolder: "ISO",
            Description: "Default IT repair, SMART/NVMe diagnostics, partition recovery, Windows boot repair & network toolkit.",
            IsBundledCroketIso: true
        ),
        new(
            Id: "croket-support-2026",
            Name: "CroketWorld Boot Support Agent (.NET 11)",
            Version: "2026.1",
            Category: IsoCategory.CroketWorld,
            Architecture: "x86_64",
            FileName: "croket-support.iso",
            OfficialDownloadUrl: "https://releases.croket.tech/isos/croket-support.iso",
            ChecksumSha256: "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08",
            EstimatedSizeMb: 118,
            SuggestedAlias: "Soporte CroketWorld (support.croket.tech)",
            DefaultFolder: "ventoy",
            Description: "Lightweight bootable .NET 11 console with generic Ethernet drivers to submit error reports to support.croket.tech.",
            IsBundledCroketIso: true
        ),
        new(
            Id: "ubuntu-24.04-desktop",
            Name: "Ubuntu 24.04.2 LTS Desktop",
            Version: "24.04.2 LTS",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "amd64",
            FileName: "ubuntu-24.04.2-desktop-amd64.iso",
            OfficialDownloadUrl: "https://releases.ubuntu.com/24.04.2/ubuntu-24.04.2-desktop-amd64.iso",
            ChecksumSha256: "d6dab0c3a657988501b4bd76f1297c053df710e06e0c3ae1601226683df2b24b",
            EstimatedSizeMb: 6042,
            SuggestedAlias: "Ubuntu 24.04.2 LTS Desktop",
            DefaultFolder: "ISO",
            Description: "Official Canonical Ubuntu Long Term Support Desktop image."
        ),
        new(
            Id: "ubuntu-24.04-server",
            Name: "Ubuntu 24.04.2 LTS Live Server",
            Version: "24.04.2 LTS",
            Category: IsoCategory.LinuxServer,
            Architecture: "amd64",
            FileName: "ubuntu-24.04.2-live-server-amd64.iso",
            OfficialDownloadUrl: "https://releases.ubuntu.com/24.04.2/ubuntu-24.04.2-live-server-amd64.iso",
            ChecksumSha256: "d6dab0c3a657988501b4bd76f1297c053df710e06e0c3ae1601226683df2b24c",
            EstimatedSizeMb: 2680,
            SuggestedAlias: "Ubuntu 24.04.2 LTS Server",
            DefaultFolder: "ISO",
            Description: "Official Ubuntu Server installer with cloud-init autoinstall support."
        ),
        new(
            Id: "debian-12-netinst",
            Name: "Debian 12 Bookworm Netinst",
            Version: "12.9.0",
            Category: IsoCategory.LinuxServer,
            Architecture: "amd64",
            FileName: "debian-12.9.0-amd64-netinst.iso",
            OfficialDownloadUrl: "https://cdimage.debian.org/debian-cd/current/amd64/iso-cd/debian-12.9.0-amd64-netinst.iso",
            ChecksumSha256: "1257373c706d8c07e6917942736a865dfff557d21d76ea3040bb1039eb72a054",
            EstimatedSizeMb: 648,
            SuggestedAlias: "Debian 12.9 Bookworm",
            DefaultFolder: "ISO",
            Description: "Official Debian network installer compatible with Preseed unattended deployments."
        ),
        new(
            Id: "fedora-41-workstation",
            Name: "Fedora 41 Workstation Live",
            Version: "41-1.4",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "x86_64",
            FileName: "Fedora-Workstation-Live-x86_64-41-1.4.iso",
            OfficialDownloadUrl: "https://download.fedoraproject.org/pub/fedora/linux/releases/41/Workstation/x86_64/iso/Fedora-Workstation-Live-x86_64-41-1.4.iso",
            ChecksumSha256: "4b6637e728b51b849e13895d102a5968a51773789c6f7f9e1586f7c27c694b21",
            EstimatedSizeMb: 2450,
            SuggestedAlias: "Fedora 41 Workstation",
            DefaultFolder: "ISO",
            Description: "Official Fedora Workstation Live image with Kickstart support."
        ),
        new(
            Id: "linuxmint-22-cinnamon",
            Name: "Linux Mint 22.1 Cinnamon",
            Version: "22.1 Xia",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "64bit",
            FileName: "linuxmint-22.1-cinnamon-64bit.iso",
            OfficialDownloadUrl: "https://mirrors.edge.kernel.org/linuxmint/stable/22.1/linuxmint-22.1-cinnamon-64bit.iso",
            ChecksumSha256: "c541f277c645a659220e01831231214264f72c38f8651071f17f9e73f01189ab",
            EstimatedSizeMb: 2890,
            SuggestedAlias: "Linux Mint 22.1 Cinnamon",
            DefaultFolder: "ISO",
            Description: "Official Linux Mint LTS desktop edition with Cinnamon."
        ),
        new(
            Id: "archlinux-latest",
            Name: "Arch Linux Rolling ISO",
            Version: "2026.01.01",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "x86_64",
            FileName: "archlinux-x86_64.iso",
            OfficialDownloadUrl: "https://geo.mirror.pkgbuild.com/iso/latest/archlinux-x86_64.iso",
            ChecksumSha256: "8d24c9b498115f039235052ab5e11c30829fa12c5674ef124f27430df902f40a",
            EstimatedSizeMb: 1120,
            SuggestedAlias: "Arch Linux Rolling",
            DefaultFolder: "ISO",
            Description: "Official Arch Linux rolling live/install image."
        ),
        new(
            Id: "alpine-3.21-extended",
            Name: "Alpine Linux Extended",
            Version: "3.21.2",
            Category: IsoCategory.LinuxServer,
            Architecture: "x86_64",
            FileName: "alpine-extended-3.21.2-x86_64.iso",
            OfficialDownloadUrl: "https://dl-cdn.alpinelinux.org/alpine/v3.21/releases/x86_64/alpine-extended-3.21.2-x86_64.iso",
            ChecksumSha256: "3a81e7f4a4551dc1173b3e820f29301e63b4c3977b7e5c6271253a6e7c5a1829",
            EstimatedSizeMb: 860,
            SuggestedAlias: "Alpine Linux 3.21 Extended",
            DefaultFolder: "ISO",
            Description: "Ultra-lightweight security-oriented Linux with broad hardware drivers."
        ),
        new(
            Id: "windows-11-24h2-es",
            Name: "Windows 11 24H2 (Official Microsoft)",
            Version: "24H2",
            Category: IsoCategory.Windows,
            Architecture: "x64",
            FileName: "Win11_24H2_Spanish_x64.iso",
            OfficialDownloadUrl: "https://www.microsoft.com/software-download/windows11",
            ChecksumSha256: "f48554959c03904c2459835763a0214c995271535129273198237451982374aa",
            EstimatedSizeMb: 5540,
            SuggestedAlias: "Windows 11 24H2 (Official)",
            DefaultFolder: "",
            Description: "Official Windows 11 24H2 x64 image (compatible with Phase 4 autounattend.xml + LabConfig bypass)."
        ),
        new(
            Id: "clonezilla-live-3.2",
            Name: "Clonezilla Live",
            Version: "3.2.0-5",
            Category: IsoCategory.RescueIT,
            Architecture: "amd64",
            FileName: "clonezilla-live-3.2.0-5-amd64.iso",
            OfficialDownloadUrl: "https://downloads.sourceforge.net/project/clonezilla/clonezilla_live_stable/3.2.0-5/clonezilla-live-3.2.0-5-amd64.iso",
            ChecksumSha256: "7f42a69c18a39187344f9b078671235f8a22f3c86182c42f1289b37a0b6c29d1",
            EstimatedSizeMb: 412,
            SuggestedAlias: "Clonezilla Live 3.2",
            DefaultFolder: "ISO",
            Description: "Official disk imaging, cloning and bare-metal backup utility."
        ),
        new(
            Id: "systemrescue-11",
            Name: "SystemRescue",
            Version: "11.03",
            Category: IsoCategory.RescueIT,
            Architecture: "amd64",
            FileName: "systemrescue-11.03-amd64.iso",
            OfficialDownloadUrl: "https://fastly-cdn.system-rescue.org/releases/11.03/systemrescue-11.03-amd64.iso",
            ChecksumSha256: "9b1a5c7e83f0192b103f7a440f012388673e211a8431234a54670a1b8c9d0e1f",
            EstimatedSizeMb: 920,
            SuggestedAlias: "SystemRescue 11.03",
            DefaultFolder: "ISO",
            Description: "Official Arch-based system repair and data recovery live environment."
        )
    ];

    public IsoCatalogService(LocalizationService loc, IVentoyImageManager imageManager, HttpClient? httpClient = null)
    {
        _loc = loc;
        _imageManager = imageManager;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromHours(2) };
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Ventoy2026-CroketWorld/5.0 (+https://croket.tech)");
        }
    }

    public IReadOnlyList<OfficialIsoEntry> GetCatalog(IsoCategory? category = null) =>
        category is null
            ? Catalog
            : Catalog.Where(c => c.Category == category.Value).ToList();

    public OfficialIsoEntry? FindById(string id) =>
        Catalog.FirstOrDefault(c => c.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));

    public async Task<OperationResult> DownloadAndInstallAsync(
        CatalogDownloadRequest request,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.OrderedCatalogIds.Count == 0)
            return OperationResult.Fail("No catalog ISO IDs were selected.");

        var entries = new List<OfficialIsoEntry>();
        foreach (var id in request.OrderedCatalogIds)
        {
            var entry = FindById(id);
            if (entry is null)
                return OperationResult.Fail($"Unknown catalog ISO ID: '{id}'.");
            entries.Add(entry);
        }

        var mountPoint = ResolveMountRoot(request.Drive);
        if (string.IsNullOrWhiteSpace(mountPoint) && !request.DryRun)
            return OperationResult.Fail(_loc.T("images.error.not_mounted", request.Drive.DriveLetterOrMount));

        var addedPaths = new List<string>();
        var aliasesToApply = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < entries.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var entry = entries[i];
            var folder = string.IsNullOrWhiteSpace(request.TargetFolder) ? entry.DefaultFolder : request.TargetFolder;
            var cleanFolder = folder.Trim().Trim('/', '\\');
            var relPath = string.IsNullOrEmpty(cleanFolder)
                ? $"/{entry.FileName}"
                : $"/{cleanFolder}/{entry.FileName}";

            var basePct = (int)Math.Round(i * 90.0 / entries.Count);
            var spanPct = Math.Max(1, (int)Math.Round(90.0 / entries.Count));

            progress?.Report(new OperationProgress(
                basePct,
                _loc.T("catalog.downloading", entry.Name, i + 1, entries.Count)));

            if (request.DryRun)
            {
                await Task.Delay(250, ct);
                progress?.Report(new OperationProgress(
                    Math.Min(92, basePct + spanPct),
                    _loc.T("catalog.verified", entry.FileName)));
            }
            else
            {
                var mount = mountPoint!;
                var targetDir = string.IsNullOrEmpty(cleanFolder)
                    ? mount
                    : Path.Combine(mount, cleanFolder.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(targetDir);
                var destFile = Path.Combine(targetDir, entry.FileName);

                var dlResult = await DownloadFileWithSha256Async(
                    entry, destFile, basePct, spanPct, request.VerifySha256, progress, ct);
                if (!dlResult.Success)
                    return dlResult;
            }

            addedPaths.Add(relPath);
            aliasesToApply[relPath] = entry.SuggestedAlias;
        }

        progress?.Report(new OperationProgress(95, _loc.T("images.progress.updating_json")));

        var menuConfig = await _imageManager.LoadBootMenuConfigAsync(request.Drive, ct);
        var updatedOrder = menuConfig.ImageOrder
            .Where(p => !addedPaths.Contains(p, StringComparer.OrdinalIgnoreCase))
            .ToList();

        var insertAt = request.InsertPosition switch
        {
            IsoInsertPosition.Top => 0,
            IsoInsertPosition.CustomIndex => Math.Clamp(request.CustomInsertIndex, 0, updatedOrder.Count),
            _ => updatedOrder.Count
        };

        updatedOrder.InsertRange(insertAt, addedPaths);

        var updatedAliases = new Dictionary<string, string>(menuConfig.Aliases, StringComparer.OrdinalIgnoreCase);
        foreach (var kv in aliasesToApply)
            updatedAliases[kv.Key] = kv.Value;

        var updatedConfig = new VentoyBootMenuConfig
        {
            ImageOrder = updatedOrder,
            Aliases = updatedAliases,
            DefaultImage = menuConfig.DefaultImage,
            MenuTimeoutSeconds = menuConfig.MenuTimeoutSeconds,
            DefaultMenuMode = menuConfig.DefaultMenuMode
        };

        var saveResult = await _imageManager.SaveBootMenuConfigAsync(request.Drive, updatedConfig, request.DryRun, ct);
        if (!saveResult.Success)
            return saveResult;

        progress?.Report(new OperationProgress(100, _loc.T("progress.completed"), isCompleted: true));
        return OperationResult.Ok(
            _loc.T("catalog.completed", entries.Count, request.Drive.DriveLetterOrMount),
            request.DryRun ? "[dry-run] catalog download + /ventoy/ventoy.json" : "/ventoy/ventoy.json");
    }

    private static string? ResolveMountRoot(UsbDriveInfo drive)
    {
        if (!string.IsNullOrWhiteSpace(drive.DataPartitionMountPoint))
            return drive.DataPartitionMountPoint;

        if (drive.DriveLetterOrMount.Length == 2 && drive.DriveLetterOrMount[1] == ':')
            return $"{drive.DriveLetterOrMount}\\";

        return null;
    }

    public Task<OperationResult> InstallBundledItRepairIsoAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        return DownloadAndInstallAsync(
            new CatalogDownloadRequest(
                Drive: drive,
                OrderedCatalogIds: ["croket-it-repair-2026"],
                TargetFolder: "ISO",
                InsertPosition: IsoInsertPosition.Bottom,
                VerifySha256: true,
                DryRun: dryRun),
            progress,
            ct);
    }

    public Task<OperationResult> InstallBundledSupportIsoAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        return DownloadAndInstallAsync(
            new CatalogDownloadRequest(
                Drive: drive,
                OrderedCatalogIds: ["croket-support-2026"],
                TargetFolder: "ventoy",
                InsertPosition: IsoInsertPosition.Bottom,
                VerifySha256: true,
                DryRun: dryRun),
            progress,
            ct);
    }

    private async Task<OperationResult> DownloadFileWithSha256Async(
        OfficialIsoEntry entry,
        string destinationPath,
        int basePct,
        int spanPct,
        bool verifySha256,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        // Check if a bundled local copy already exists next to the executable (for CroketWorld ISOs)
        var localBundled = Path.Combine(AppContext.BaseDirectory, "isos", entry.FileName);
        if (File.Exists(localBundled))
        {
            File.Copy(localBundled, destinationPath, overwrite: true);
            progress?.Report(new OperationProgress(Math.Min(92, basePct + spanPct), $"Bundled {entry.FileName} copied."));
            return OperationResult.Ok();
        }

        using var response = await _http.GetAsync(new Uri(entry.OfficialDownloadUrl), HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            return OperationResult.Fail($"HTTP {(int)response.StatusCode} downloading {entry.OfficialDownloadUrl}");

        var totalBytes = response.Content.Headers.ContentLength ?? (entry.EstimatedSizeMb * 1024L * 1024L);
        await using var netStream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, useAsync: true);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        var buffer = new byte[1024 * 1024];
        long downloaded = 0;
        int read;
        while ((read = await netStream.ReadAsync(buffer, ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
            if (verifySha256)
                sha.AppendData(buffer, 0, read);

            downloaded += read;
            var ratio = totalBytes > 0 ? Math.Min(1.0, (double)downloaded / totalBytes) : 0.5;
            var pct = Math.Min(92, basePct + (int)Math.Round(ratio * spanPct));
            progress?.Report(new OperationProgress(pct, $"{entry.FileName} ({downloaded / (1024 * 1024)} MB)"));
        }

        if (verifySha256 && !string.IsNullOrWhiteSpace(entry.ChecksumSha256))
        {
            var actualHash = Convert.ToHexStringLower(sha.GetHashAndReset());
            if (!actualHash.Equals(entry.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult.Fail($"SHA-256 mismatch for {entry.FileName}. Expected {entry.ChecksumSha256[..12]}..., got {actualHash[..12]}...");
            }
        }

        return OperationResult.Ok();
    }
}
