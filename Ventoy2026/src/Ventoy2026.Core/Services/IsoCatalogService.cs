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
    private readonly IReadOnlyList<OfficialIsoEntry> _catalog;

    private static readonly OfficialIsoEntry[] Catalog =
    [
        new(
            Id: "croket-it-repair-2026",
            Name: "CroketWorld IT Repair & Maintenance 2026",
            Version: "2026.1",
            Category: IsoCategory.CroketWorld,
            Architecture: "x86_64",
            FileName: "CroketWorld-IT-Repair-2026.iso",
            OfficialDownloadUrl: "",
            ChecksumSha256: "",
            EstimatedSizeMb: 780,
            SuggestedAlias: "CroketWorld IT Repair & Maintenance 2026",
            DefaultFolder: "ISO",
            Description: "Default IT repair, SMART/NVMe diagnostics, partition recovery, Windows boot repair & network toolkit.",
            IsBundledCroketIso: true,
            UnavailableReason: "This ISO has not been published yet. Build it with iso-builders/build-it-repair-iso.sh and place it in the isos folder next to the program."
        ),
        new(
            Id: "croket-support-2026",
            Name: "CroketWorld Boot Support Agent (.NET 11)",
            Version: "2026.1",
            Category: IsoCategory.CroketWorld,
            Architecture: "x86_64",
            FileName: "croket-support.iso",
            OfficialDownloadUrl: "",
            ChecksumSha256: "",
            EstimatedSizeMb: 118,
            SuggestedAlias: "Soporte CroketWorld (support.croket.tech)",
            DefaultFolder: "ventoy",
            Description: "Lightweight bootable .NET 11 console with generic Ethernet drivers to submit error reports to support.croket.tech.",
            IsBundledCroketIso: true,
            UnavailableReason: "This ISO has not been published yet. Build it with iso-builders/build-support-iso.sh and place it in the isos folder next to the program."
        ),
        new(
            Id: "ubuntu-24.04-desktop",
            Name: "Ubuntu 24.04.5 LTS Desktop",
            Version: "24.04.5.1 LTS",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "amd64",
            FileName: "ubuntu-24.04.5.1-desktop-amd64.iso",
            OfficialDownloadUrl: "https://releases.ubuntu.com/24.04/ubuntu-24.04.5.1-desktop-amd64.iso",
            ChecksumSha256: "4da4a0c9035da8e68a59a838674f403f0a54472c78a83b4fb7f78d03588f85a7",
            EstimatedSizeMb: 5961,
            SuggestedAlias: "Ubuntu 24.04.5 LTS Desktop",
            DefaultFolder: "ISO",
            Description: "Official Canonical Ubuntu Long Term Support Desktop image.",
            ChecksumSourceUrl: "https://releases.ubuntu.com/24.04/SHA256SUMS"
        ),
        new(
            Id: "ubuntu-24.04-server",
            Name: "Ubuntu 24.04.5 LTS Live Server",
            Version: "24.04.5 LTS",
            Category: IsoCategory.LinuxServer,
            Architecture: "amd64",
            FileName: "ubuntu-24.04.5-live-server-amd64.iso",
            OfficialDownloadUrl: "https://releases.ubuntu.com/24.04/ubuntu-24.04.5-live-server-amd64.iso",
            ChecksumSha256: "97f3d7ffb032c3eb3b23d2c8be9cc76e60c2c1f2c0146ba5ba9fe01cafae0fd8",
            EstimatedSizeMb: 3891,
            SuggestedAlias: "Ubuntu 24.04.5 LTS Server",
            DefaultFolder: "ISO",
            Description: "Official Ubuntu Server installer with cloud-init autoinstall support.",
            ChecksumSourceUrl: "https://releases.ubuntu.com/24.04/SHA256SUMS"
        ),
        new(
            Id: "debian-12-netinst",
            Name: "Debian 12 Bookworm Netinst",
            Version: "12.15.0",
            Category: IsoCategory.LinuxServer,
            Architecture: "amd64",
            FileName: "debian-12.15.0-amd64-netinst.iso",
            OfficialDownloadUrl: "https://cdimage.debian.org/cdimage/archive/12.15.0/amd64/iso-cd/debian-12.15.0-amd64-netinst.iso",
            ChecksumSha256: "cd4462c06aa8892e692c0c4b9c17802f38c8ab8690e85cbfb5ccaa5956e9af17",
            EstimatedSizeMb: 677,
            SuggestedAlias: "Debian 12.15 Bookworm",
            DefaultFolder: "ISO",
            Description: "Official Debian network installer compatible with Preseed unattended deployments.",
            ChecksumSourceUrl: "https://cdimage.debian.org/cdimage/archive/12.15.0/amd64/iso-cd/SHA256SUMS"
        ),
        new(
            Id: "fedora-44-workstation",
            Name: "Fedora 44 Workstation Live",
            Version: "44-1.7",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "x86_64",
            FileName: "Fedora-Workstation-Live-44-1.7.x86_64.iso",
            OfficialDownloadUrl: "https://download.fedoraproject.org/pub/fedora/linux/releases/44/Workstation/x86_64/iso/Fedora-Workstation-Live-44-1.7.x86_64.iso",
            ChecksumSha256: "1620295f6a00c27c3208f0c00b8ece4eab1ec69b9002152d97488bf26a426ddf",
            EstimatedSizeMb: 2720,
            SuggestedAlias: "Fedora 44 Workstation",
            DefaultFolder: "ISO",
            Description: "Official Fedora Workstation Live image with Kickstart support.",
            ChecksumSourceUrl: "https://dl.fedoraproject.org/pub/fedora/linux/releases/44/Workstation/x86_64/iso/Fedora-Workstation-44-1.7-x86_64-CHECKSUM"
        ),
        new(
            Id: "linuxmint-22-cinnamon",
            Name: "Linux Mint 22.3 Cinnamon",
            Version: "22.3",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "64bit",
            FileName: "linuxmint-22.3-cinnamon-64bit.iso",
            OfficialDownloadUrl: "https://mirrors.edge.kernel.org/linuxmint/stable/22.3/linuxmint-22.3-cinnamon-64bit.iso",
            ChecksumSha256: "a081ab202cfda17f6924128dbd2de8b63518ac0531bcfe3f1a1b88097c459bd4",
            EstimatedSizeMb: 2948,
            SuggestedAlias: "Linux Mint 22.3 Cinnamon",
            DefaultFolder: "ISO",
            Description: "Official Linux Mint LTS desktop edition with Cinnamon.",
            ChecksumSourceUrl: "https://mirrors.edge.kernel.org/linuxmint/stable/22.3/sha256sum.txt"
        ),
        new(
            Id: "archlinux-2026.12",
            Name: "Arch Linux 2026.12.01",
            Version: "2026.12.01",
            Category: IsoCategory.LinuxDesktop,
            Architecture: "x86_64",
            FileName: "archlinux-2026.12.01-x86_64.iso",
            OfficialDownloadUrl: "https://archive.archlinux.org/iso/2026.12.01/archlinux-2026.12.01-x86_64.iso",
            ChecksumSha256: "f8afaefe7db7f33017f6b510526f565867b4482977c68e8b2d3b6471f274f468",
            EstimatedSizeMb: 1271,
            SuggestedAlias: "Arch Linux 2026.12.01",
            DefaultFolder: "ISO",
            Description: "Official Arch Linux rolling live/install image.",
            ChecksumSourceUrl: "https://archive.archlinux.org/iso/2026.12.01/sha256sums.txt"
        ),
        new(
            Id: "alpine-3.25-extended",
            Name: "Alpine Linux Extended",
            Version: "3.25.1",
            Category: IsoCategory.LinuxServer,
            Architecture: "x86_64",
            FileName: "alpine-extended-3.25.1-x86_64.iso",
            OfficialDownloadUrl: "https://dl-cdn.alpinelinux.org/alpine/v3.25/releases/x86_64/alpine-extended-3.25.1-x86_64.iso",
            ChecksumSha256: "13aafcc944ad8d6a57c1ebc1b1c732f898cf7a32a093109e06c58b665d110a08",
            EstimatedSizeMb: 1503,
            SuggestedAlias: "Alpine Linux 3.25 Extended",
            DefaultFolder: "ISO",
            Description: "Ultra-lightweight security-oriented Linux with broad hardware drivers.",
            ChecksumSourceUrl: "https://dl-cdn.alpinelinux.org/alpine/latest-stable/releases/x86_64/latest-releases.yaml"
        ),
        new(
            Id: "windows-11-24h2-es",
            Name: "Windows 11 24H2 (Official Microsoft)",
            Version: "24H2",
            Category: IsoCategory.Windows,
            Architecture: "x64",
            FileName: "Win11_24H2_Spanish_x64.iso",
            OfficialDownloadUrl: "https://www.microsoft.com/software-download/windows11",
            ChecksumSha256: "",
            EstimatedSizeMb: 5540,
            SuggestedAlias: "Windows 11 24H2 (Official)",
            DefaultFolder: "",
            Description: "Official Windows 11 24H2 x64 image (compatible with Phase 4 autounattend.xml + LabConfig bypass).",
            UnavailableReason: "Microsoft does not offer a permanent direct link. Download the ISO from https://www.microsoft.com/software-download/windows11 and add it with: images add."
        ),
        new(
            Id: "clonezilla-live-3.3",
            Name: "Clonezilla Live",
            Version: "3.3.5-12",
            Category: IsoCategory.RescueIT,
            Architecture: "amd64",
            FileName: "clonezilla-live-3.3.5-12-amd64.iso",
            OfficialDownloadUrl: "https://downloads.sourceforge.net/project/clonezilla/clonezilla_live_stable/3.3.5-12/clonezilla-live-3.3.5-12-amd64.iso",
            ChecksumSha256: "d8f41acfa1cd7c97e6f1d6a661aaa5cfe951066667f3913a326993d1640a4a1c",
            EstimatedSizeMb: 503,
            SuggestedAlias: "Clonezilla Live 3.3",
            DefaultFolder: "ISO",
            Description: "Official disk imaging, cloning and bare-metal backup utility.",
            ChecksumSourceUrl: "https://clonezilla.org/downloads/stable/checksums.php"
        ),
        new(
            Id: "systemrescue-13",
            Name: "SystemRescue",
            Version: "13.04",
            Category: IsoCategory.RescueIT,
            Architecture: "amd64",
            FileName: "systemrescue-13.04-amd64.iso",
            OfficialDownloadUrl: "https://fastly-cdn.system-rescue.org/releases/13.04/systemrescue-13.04-amd64.iso",
            ChecksumSha256: "0bceef177de6a39b7088a2625ab9100b953470d02948a03fe81f5ee9dba68938",
            EstimatedSizeMb: 1384,
            SuggestedAlias: "SystemRescue 13.04",
            DefaultFolder: "ISO",
            Description: "Official Arch-based system repair and data recovery live environment.",
            ChecksumSourceUrl: "https://www.system-rescue.org/releases/13.04/systemrescue-13.04-amd64.iso.sha256"
        )
    ];

    public IsoCatalogService(LocalizationService loc, IVentoyImageManager imageManager, HttpClient? httpClient = null, IReadOnlyList<OfficialIsoEntry>? catalog = null)
    {
        _catalog = catalog ?? Catalog;
        _loc = loc;
        _imageManager = imageManager;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromHours(2) };
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Ventoy2026-CroketWorld/0.0.1 (+https://croket.tech)");
        }
    }

    public IReadOnlyList<OfficialIsoEntry> GetCatalog(IsoCategory? category = null) =>
        _catalog.Where(c => IsAvailable(c) && (category is null || c.Category == category.Value)).ToList();

    /// <summary>True when the ISO has an official download or a local copy in the isos folder.</summary>
    private static bool IsAvailable(OfficialIsoEntry entry) =>
        entry.UnavailableReason is null || File.Exists(GetLocalBundledPath(entry));

    private static string GetLocalBundledPath(OfficialIsoEntry entry) =>
        Path.Combine(AppContext.BaseDirectory, "isos", entry.FileName);

    public OfficialIsoEntry? FindById(string id) =>
        _catalog.FirstOrDefault(c => c.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));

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
            if (!IsAvailable(entry))
                return OperationResult.Fail($"{entry.Name}: {entry.UnavailableReason}");
            entries.Add(entry);
        }

        var mountPoint = VentoyDriveFiles.GetMountRoot(request.Drive);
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
                progress?.Report(new OperationProgress(
                    Math.Min(92, basePct + spanPct),
                    _loc.T("catalog.preview", entry.FileName)));
            }
            else
            {
                var mount = mountPoint!;
                var targetDir = string.IsNullOrEmpty(cleanFolder)
                    ? mount
                    : Path.Combine(mount, cleanFolder.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(targetDir);
                var destFile = Path.Combine(targetDir, entry.FileName);

                var dlResult = await TryDownloadAsync(
                    entry, destFile, basePct, spanPct, request.VerifySha256, progress, ct);
                if (!dlResult.Success)
                    return dlResult;
            }

            addedPaths.Add(relPath);
            aliasesToApply[relPath] = entry.SuggestedAlias;
        }

        progress?.Report(new OperationProgress(95, _loc.T("images.progress.updating_json")));

        if (request.DryRun)
        {
            progress?.Report(new OperationProgress(100, _loc.T("progress.completed"), isCompleted: true));
            return OperationResult.Ok($"[DRY-RUN] {_loc.T("catalog.completed", entries.Count, request.Drive.DriveLetterOrMount)}", "[dry-run] catalog download + /ventoy/ventoy.json");
        }

        var menuConfig = await _imageManager.LoadBootMenuConfigAsync(request.Drive, ct);

        // Without a list, Ventoy shows every image: the new ones take their place among them.
        var currentOrder = menuConfig.ImageOrder.Count > 0
            ? menuConfig.ImageOrder
            : [.. (await _imageManager.ListImagesAsync(request.Drive, ct)).Select(image => image.RelativePath)];
        var updatedOrder = currentOrder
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

        var saveResult = await _imageManager.SaveBootMenuConfigAsync(request.Drive, updatedConfig, dryRun: false, ct);
        if (!saveResult.Success)
            return saveResult;

        progress?.Report(new OperationProgress(100, _loc.T("progress.completed"), isCompleted: true));
        return OperationResult.Ok(
            _loc.T("catalog.completed", entries.Count, request.Drive.DriveLetterOrMount),
            "/ventoy/ventoy.json");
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

    /// <summary>Downloads a file. Without network, or with the drive full or removed, it says so instead of closing the program.</summary>
    private async Task<OperationResult> TryDownloadAsync(
        OfficialIsoEntry entry,
        string destinationPath,
        int basePct,
        int spanPct,
        bool verifySha256,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        try
        {
            return await DownloadFileWithSha256Async(entry, destinationPath, basePct, spanPct, verifySha256, progress, ct);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException)
        {
            return OperationResult.Fail(_loc.T("catalog.download_failed", entry.FileName, exception.Message));
        }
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
        var localBundled = GetLocalBundledPath(entry);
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

        // Linux needs a folder that exists, and the file is not there yet.
        var free = new DriveInfo(Path.GetDirectoryName(Path.GetFullPath(destinationPath))!).AvailableFreeSpace;
        if (totalBytes > free)
        {
            return OperationResult.Fail(_loc.T("catalog.no_space", entry.FileName, totalBytes >> 20, free >> 20));
        }

        // Download next to the target and rename at the end, so a failed or tampered download never looks bootable.
        var partialPath = destinationPath + ".part";
        try
        {
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var netStream = await response.Content.ReadAsStreamAsync(ct))
            await using (var fileStream = new FileStream(partialPath, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024, useAsync: true))
            {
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
            }

            if (verifySha256)
            {
                var actualHash = Convert.ToHexStringLower(sha.GetHashAndReset());
                if (!actualHash.Equals(entry.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
                {
                    return OperationResult.Fail($"SHA-256 mismatch for {entry.FileName}. Expected {entry.ChecksumSha256}, got {actualHash}.");
                }

                progress?.Report(new OperationProgress(Math.Min(92, basePct + spanPct), _loc.T("catalog.verified", entry.FileName)));
            }

            File.Move(partialPath, destinationPath, overwrite: true);
        }
        finally
        {
            File.Delete(partialPath);
        }

        return OperationResult.Ok();
    }
}
