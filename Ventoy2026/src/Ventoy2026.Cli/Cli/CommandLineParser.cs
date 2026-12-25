using System.Globalization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Cli.Cli;

public enum CliCommandKind
{
    Interactive,
    Help,
    Version,
    List,
    Install,
    Update,
    ImagesList,
    ImagesAdd,
    ImagesRemove,
    MenuShow,
    MenuOrder,
    MenuAlias,
    UnattendedList,
    UnattendedCreate,
    UnattendedRemove,
    CatalogList,
    CatalogDownload,
    LangList,
    LangImport,
    LangExport,
    RepairInstall,
    Error
}

public sealed record ParsedCommand
{
    public CliCommandKind Kind { get; init; } = CliCommandKind.Interactive;
    public string? ErrorMessage { get; init; }
    public string? LanguageOverride { get; init; }
    public string? DriveTarget { get; init; }

    /// <summary>Gets the identifier of the chosen drive. If the drive has another one, nothing is written.</summary>
    public string? HardwareId { get; init; }

    /// <summary>Gets the model of the chosen drive. It is needed if the drive gives no serial number.</summary>
    public string? HardwareModel { get; init; }

    /// <summary>Gets the size in bytes of the chosen drive. It is needed if the drive gives no serial number.</summary>
    public long? HardwareSize { get; init; }

    /// <summary>Gets a value indicating whether to go on without knowing if a protection will stop the installer.</summary>
    public bool AcceptsProtectionRisk { get; init; }
    public bool UpdateAll { get; init; }
    public bool InstalledOnly { get; init; }
    public PartitionStyle PartitionStyle { get; init; } = PartitionStyle.Mbr;
    public FileSystemType FileSystem { get; init; } = FileSystemType.ExFat;
    public ClusterSizeOption ClusterSize { get; init; } = ClusterSizeOption.Default;
    public long ReservedSpaceMb { get; init; }
    public bool Align4Kb { get; init; } = true;
    public bool SecureBoot { get; init; } = true;

    /// <summary>Gets the boot menu that is written.</summary>
    public BootMenu BootMenu { get; init; }
    public string VolumeLabel { get; init; } = "Ventoy";
    public bool AutoConfirm { get; init; }
    public bool DryRun { get; init; }
    public bool JsonOutput { get; init; }

    // Phase 2: Bootable images & Ventoy boot menu order
    public string? SourceFilePath { get; init; }
    public string? TargetSubFolder { get; init; }
    public string? ImagePath { get; init; }
    public string? MenuAlias { get; init; }
    public IReadOnlyList<string> OrderedImages { get; init; } = [];
    public string? DefaultImage { get; init; }
    public int? MenuTimeoutSeconds { get; init; }
    public VentoyMenuMode? MenuMode { get; init; }

    // Phase 4: Unattended installations (auto_install)
    public UnattendedOsFamily UnattendedOsFamily { get; init; } = UnattendedOsFamily.Windows11;
    public string ComputerName { get; init; } = "CROKET-PC";
    public string Username { get; init; } = "croket";
    public string Password { get; init; } = string.Empty;
    public string Locale { get; init; } = "es-ES";
    public string KeyboardLayout { get; init; } = "es";
    public string TimeZone { get; init; } = "Romance Standard Time";
    public string? ProductKey { get; init; }
    public bool BypassWin11Requirements { get; init; } = true;
    public bool EnableSsh { get; init; } = true;
    public bool SkipOobe { get; init; } = true;
    public bool AutoPartitionDisk { get; init; } = true;

    // Phase 5A: Official ISO Catalog
    public IReadOnlyList<string> CatalogIds { get; init; } = [];
    public IsoCategory? CatalogCategory { get; init; }
    public IsoInsertPosition CatalogInsertPosition { get; init; } = IsoInsertPosition.Bottom;
    public bool VerifySha256 { get; init; } = true;

    // Phase 5B: External translations (.json / .crkwtranslation)
    public string? TranslationCode { get; init; }
    public string? OutputFilePath { get; init; }

    // Phase 7 & 8: Bundled IT Repair & Support ISO
    public bool IncludeSupportIso { get; init; }
}

public static class CommandLineParser
{
    public static ParsedCommand Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Length == 0)
        {
            return new ParsedCommand { Kind = CliCommandKind.Interactive };
        }

        string? lang = null;
        string? drive = null;
        string? hardwareId = null;
        string? hardwareModel = null;
        long? hardwareSize = null;
        bool acceptsProtectionRisk = false;
        bool updateAll = false;
        bool installedOnly = false;
        var partition = PartitionStyle.Mbr;
        var fs = FileSystemType.ExFat;
        var cluster = ClusterSizeOption.Default;
        long reservedMb = 0;
        bool align4k = true;
        bool secureBoot = true;
        var bootMenu = BootMenu.Official;
        string label = "Ventoy";
        bool autoConfirm = false;
        bool dryRun = false;
        bool jsonOutput = false;

        string? sourceFile = null;
        string? targetFolder = null;
        string? imagePath = null;
        string? menuAlias = null;
        var orderedImages = new List<string>();
        string? defaultImage = null;
        int? timeoutSeconds = null;
        VentoyMenuMode? menuMode = null;

        var unattendedOs = UnattendedOsFamily.Windows11;
        string computerName = "CROKET-PC";
        string username = "croket";
        string password = string.Empty;
        string locale = "es-ES";
        string keyboardLayout = "es";
        string timeZone = "Romance Standard Time";
        string? productKey = null;
        bool bypassWin11 = true;
        bool enableSsh = true;
        bool skipOobe = true;
        bool autoPartition = true;

        var catalogIds = new List<string>();
        IsoCategory? catalogCategory = null;
        var catalogPos = IsoInsertPosition.Bottom;
        bool verifySha256 = true;
        string? translationCode = null;
        string? outputPath = null;
        bool includeSupportIso = false;

        var kind = CliCommandKind.Interactive;
        int startIndex = 0;

        var first = args[0].Trim().ToUpperInvariant();
        switch (first)
        {
            case "-H":
            case "--HELP":
            case "HELP":
                kind = CliCommandKind.Help;
                startIndex = 1;
                break;
            case "-V":
            case "--VERSION":
            case "VERSION":
                kind = CliCommandKind.Version;
                startIndex = 1;
                break;
            case "LIST":
                kind = CliCommandKind.List;
                startIndex = 1;
                break;
            case "INSTALL":
                kind = CliCommandKind.Install;
                startIndex = 1;
                break;
            case "UPDATE":
                kind = CliCommandKind.Update;
                startIndex = 1;
                break;
            case "IMAGES":
            case "IMAGE":
            {
                if (args.Length < 2)
                {
                    return Error("Missing subcommand for 'images'. Use: list, add, remove.", lang);
                }
                var sub = args[1].Trim().ToUpperInvariant();
                kind = sub switch
                {
                    "LIST" or "LS" => CliCommandKind.ImagesList,
                    "ADD" or "COPY" => CliCommandKind.ImagesAdd,
                    "REMOVE" or "RM" or "DELETE" => CliCommandKind.ImagesRemove,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error)
                {
                    return Error($"Unknown 'images' subcommand '{args[1]}'. Use: list, add, remove.", lang);
                }
                startIndex = 2;
                break;
            }
            case "MENU":
            {
                if (args.Length < 2)
                {
                    return Error("Missing subcommand for 'menu'. Use: show, order, alias.", lang);
                }
                var sub = args[1].Trim().ToUpperInvariant();
                kind = sub switch
                {
                    "SHOW" or "GET" or "VIEW" => CliCommandKind.MenuShow,
                    "ORDER" or "SET" or "SORT" => CliCommandKind.MenuOrder,
                    "ALIAS" or "RENAME" => CliCommandKind.MenuAlias,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error)
                {
                    return Error($"Unknown 'menu' subcommand '{args[1]}'. Use: show, order, alias.", lang);
                }
                startIndex = 2;
                break;
            }
            case "UNATTENDED":
            case "AUTO":
            case "AUTO-INSTALL":
            {
                if (args.Length < 2)
                {
                    return Error("Missing subcommand for 'unattended'. Use: list, create, remove.", lang);
                }
                var sub = args[1].Trim().ToUpperInvariant();
                kind = sub switch
                {
                    "LIST" or "LS" => CliCommandKind.UnattendedList,
                    "CREATE" or "ADD" or "SET" => CliCommandKind.UnattendedCreate,
                    "REMOVE" or "RM" or "DELETE" => CliCommandKind.UnattendedRemove,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error)
                {
                    return Error($"Unknown 'unattended' subcommand '{args[1]}'. Use: list, create, remove.", lang);
                }
                startIndex = 2;
                break;
            }
            case "CATALOG":
            case "ISOS":
            {
                if (args.Length < 2) return Error("Missing subcommand for 'catalog'. Use: list, download.", lang);
                var sub = args[1].Trim().ToUpperInvariant();
                kind = sub switch
                {
                    "LIST" or "LS" => CliCommandKind.CatalogList,
                    "DOWNLOAD" or "DL" or "INSTALL" => CliCommandKind.CatalogDownload,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error) return Error($"Unknown 'catalog' subcommand '{args[1]}'. Use: list, download.", lang);
                startIndex = 2;
                break;
            }
            case "LANG":
            case "TRANSLATIONS":
            {
                if (args.Length < 2) return Error("Missing subcommand for 'lang'. Use: list, import, export.", lang);
                var sub = args[1].Trim().ToUpperInvariant();
                kind = sub switch
                {
                    "LIST" or "LS" => CliCommandKind.LangList,
                    "IMPORT" or "ADD" => CliCommandKind.LangImport,
                    "EXPORT" => CliCommandKind.LangExport,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error) return Error($"Unknown 'lang' subcommand '{args[1]}'. Use: list, import, export.", lang);
                startIndex = 2;
                break;
            }
            case "REPAIR":
            case "IT-REPAIR":
            {
                if (args.Length < 2 || args[1].Trim().ToUpperInvariant() is not ("INSTALL" or "ADD"))
                    return Error("Use 'ventoy2026 repair install --drive <USB> [--include-support]'.", lang);
                kind = CliCommandKind.RepairInstall;
                startIndex = 2;
                break;
            }
            default:
                if (first.StartsWith('-', StringComparison.Ordinal))
                {
                    kind = CliCommandKind.Interactive;
                    startIndex = 0;
                }
                else
                {
                    return Error($"Unknown command '{args[0]}'.", lang);
                }
                break;
        }

        for (int i = startIndex; i < args.Length; i++)
        {
            var token = args[i].Trim();
            string? NextValue() => i + 1 < args.Length ? args[++i] : null;

            switch (token.ToUpperInvariant())
            {
                case "-H":
                case "--HELP":
                    return new ParsedCommand { Kind = CliCommandKind.Help, LanguageOverride = lang };

                case "-V":
                case "--VERSION":
                    return new ParsedCommand { Kind = CliCommandKind.Version, LanguageOverride = lang };

                case "--LANG":
                case "-L":
                    lang = NextValue();
                    break;

                case "--DRIVE":
                case "-D":
                    drive = NextValue();
                    break;

                case "--HARDWARE-ID":
                    hardwareId = NextValue() ?? string.Empty;
                    break;

                case "--HARDWARE-MODEL":
                    hardwareModel = NextValue();
                    break;

                case "--ACCEPT-PROTECTION-RISK":
                    acceptsProtectionRisk = true;
                    break;

                case "--HARDWARE-SIZE":
                    var sizeText = NextValue();
                    if (!long.TryParse(sizeText, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes)) return Error($"Invalid --hardware-size value '{sizeText}'. Use the size in bytes.", lang);
                    hardwareSize = bytes;
                    break;

                case "--ALL":
                case "-A":
                    updateAll = true;
                    break;

                case "--INSTALLED-ONLY":
                    installedOnly = true;
                    break;

                case "--PARTITION":
                case "-P":
                    var pVal = NextValue()?.ToUpperInvariant();
                    if (pVal == "GPT") partition = PartitionStyle.Gpt;
                    else if (pVal == "MBR") partition = PartitionStyle.Mbr;
                    else return Error($"Invalid --partition value '{pVal}'. Use 'mbr' or 'gpt'.", lang);
                    break;

                case "--FS":
                case "-F":
                    var fsVal = NextValue()?.ToUpperInvariant();
                    fs = fsVal switch
                    {
                        "EXFAT" => FileSystemType.ExFat,
                        "NTFS" => FileSystemType.Ntfs,
                        "FAT32" => FileSystemType.Fat32,
                        "UDF" => FileSystemType.Udf,
                        "EXT4" => FileSystemType.Ext4,
                        "EXT3" => FileSystemType.Ext3,
                        "EXT2" => FileSystemType.Ext2,
                        "BTRFS" => FileSystemType.Btrfs,
                        "XFS" => FileSystemType.Xfs,
                        _ => (FileSystemType)(-1)
                    };
                    if ((int)fs == -1) return Error($"Invalid --fs value '{fsVal}'.", lang);
                    break;

                case "--CLUSTER":
                case "-C":
                    var cVal = NextValue();
                    if (!ClusterSizeOption.TryParse(cVal, out cluster))
                    {
                        return Error($"Invalid --cluster value '{cVal}'. Use 'default', '2kb'..'512kb', or '1mb'..'32mb'.", lang);
                    }
                    break;

                case "--RESERVE":
                case "-R":
                    var rVal = NextValue();
                    if (!SpaceSizeParser.TryParseToMegabytes(rVal, out reservedMb))
                    {
                        return Error($"Invalid --reserve value '{rVal}'. Examples: '1gb', '512mb'.", lang);
                    }
                    break;

                case "--ALIGN4K":
                    var aVal = NextValue()?.ToUpperInvariant();
                    if (aVal is "TRUE" or "1" or "Y" or "YES" or "S" or "SI") align4k = true;
                    else if (aVal is "FALSE" or "0" or "N" or "NO") align4k = false;
                    else return Error($"Invalid --align4k value '{aVal}'. Use 'true' or 'false'.", lang);
                    break;

                case "--NO-SECURE-BOOT":
                    secureBoot = false;
                    break;

                case "--BOOT-MENU":
                    var menuName = NextValue()?.ToUpperInvariant();
                    if (menuName == "OFFICIAL") bootMenu = BootMenu.Official;
                    else if (menuName == "CROKETWORLD") bootMenu = BootMenu.CroketWorld;
                    else return Error($"Invalid --boot-menu value '{menuName}'. Use 'official' or 'croketworld'.", lang);
                    break;

                case "--LABEL":
                    label = NextValue() ?? "Ventoy";
                    break;

                case "--FILE":
                case "--SOURCE":
                    sourceFile = NextValue();
                    break;

                case "--FOLDER":
                case "--DEST":
                    targetFolder = NextValue();
                    break;

                case "--IMAGE":
                    imagePath = NextValue();
                    break;

                case "--ALIAS":
                    menuAlias = NextValue();
                    break;

                case "--IMAGES":
                case "--ORDER":
                {
                    var rawList = NextValue();
                    if (!string.IsNullOrWhiteSpace(rawList))
                    {
                        foreach (var item in rawList.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        {
                            orderedImages.Add(VentoyImageFormats.NormalizeVentoyPath(item));
                        }
                    }
                    break;
                }

                case "--DEFAULT":
                case "--DEFAULT-IMAGE":
                    defaultImage = NextValue();
                    break;

                case "--TIMEOUT":
                {
                    var tVal = NextValue();
                    if (!int.TryParse(tVal, out var sec) || sec < 0)
                    {
                        return Error($"Invalid --timeout value '{tVal}'. Use a non-negative integer (seconds).", lang);
                    }
                    timeoutSeconds = sec;
                    break;
                }

                case "--MODE":
                {
                    var mVal = NextValue()?.ToUpperInvariant();
                    if (mVal is "LIST" or "LISTVIEW" or "0") menuMode = VentoyMenuMode.ListView;
                    else if (mVal is "TREE" or "TREEVIEW" or "1") menuMode = VentoyMenuMode.TreeView;
                    else return Error($"Invalid --mode value '{mVal}'. Use 'list' or 'tree'.", lang);
                    break;
                }

                case "--OS":
                {
                    var osVal = NextValue();
                    if (!UnattendedProfile.TryParseOsFamily(osVal, out unattendedOs))
                    {
                        return Error($"Invalid --os value '{osVal}'. Use: win11, win10, ubuntu, debian, fedora.", lang);
                    }
                    break;
                }

                case "--HOSTNAME":
                case "--COMPUTER":
                    computerName = NextValue() ?? "CROKET-PC";
                    break;

                case "--USER":
                case "--USERNAME":
                    username = NextValue() ?? "croket";
                    break;

                case "--PASSWORD":
                case "--PASS":
                    // Without a value, do not take the next option as the password: one is generated instead.
                    var hasPasswordValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
                    password = hasPasswordValue ? args[++i] : string.Empty;
                    break;

                case "--LOCALE":
                    locale = NextValue() ?? "es-ES";
                    break;

                case "--KEYBOARD":
                case "--KB":
                    keyboardLayout = NextValue() ?? "es";
                    break;

                case "--TZ":
                case "--TIMEZONE":
                    timeZone = NextValue() ?? "Romance Standard Time";
                    break;

                case "--PRODUCT-KEY":
                case "--KEY":
                    productKey = NextValue();
                    break;

                case "--BYPASS-WIN11":
                    bypassWin11 = true;
                    break;

                case "--NO-BYPASS-WIN11":
                    bypassWin11 = false;
                    break;

                case "--SSH":
                    enableSsh = true;
                    break;

                case "--NO-SSH":
                    enableSsh = false;
                    break;

                case "--NO-SKIP-OOBE":
                    skipOobe = false;
                    break;

                case "--NO-AUTO-PARTITION":
                    autoPartition = false;
                    break;

                case "--IDS":
                {
                    var rawIds = NextValue();
                    if (!string.IsNullOrWhiteSpace(rawIds))
                    {
                        foreach (var id in rawIds.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            catalogIds.Add(id);
                    }
                    break;
                }

                case "--CATEGORY":
                {
                    var cat = NextValue()?.ToUpperInvariant();
                    catalogCategory = cat switch
                    {
                        "WINDOWS" or "WIN" => IsoCategory.Windows,
                        "LINUX" or "DESKTOP" or "LINUXDESKTOP" => IsoCategory.LinuxDesktop,
                        "SERVER" or "LINUXSERVER" => IsoCategory.LinuxServer,
                        "RESCUE" or "IT" or "RESCUEIT" => IsoCategory.RescueIT,
                        "CROKET" or "CROKETWORLD" => IsoCategory.CroketWorld,
                        _ => null
                    };
                    if (catalogCategory is null)
                    {
                        return Error($"Invalid --category value '{cat}'. Use: windows, linux, server, rescue, croket.", lang);
                    }

                    break;
                }

                case "--POSITION":
                case "--POS":
                {
                    var pos = NextValue()?.ToUpperInvariant();
                    if (pos is "TOP" or "FIRST" or "1") catalogPos = IsoInsertPosition.Top;
                    else if (pos is "BOTTOM" or "LAST" or "2") catalogPos = IsoInsertPosition.Bottom;
                    else return Error($"Invalid --position value '{pos}'. Use 'top' or 'bottom'.", lang);
                    break;
                }

                case "--NO-SHA256":
                    verifySha256 = false;
                    break;

                case "--CODE":
                    translationCode = NextValue();
                    break;

                case "--OUT":
                case "--OUTPUT":
                    outputPath = NextValue();
                    break;

                case "--INCLUDE-SUPPORT":
                    includeSupportIso = true;
                    break;

                case "--YES":
                case "-Y":
                    autoConfirm = true;
                    break;

                case "--DRY-RUN":
                    dryRun = true;
                    break;

                case "--JSON":
                case "--JSON-PROGRESS":
                    jsonOutput = true;
                    break;

                default:
                    return Error($"Unknown option '{token}'.", lang);
            }
        }

        return new ParsedCommand
        {
            Kind = kind,
            LanguageOverride = lang,
            DriveTarget = drive,
            HardwareId = hardwareId,
            HardwareModel = hardwareModel,
            HardwareSize = hardwareSize,
            AcceptsProtectionRisk = acceptsProtectionRisk,
            UpdateAll = updateAll,
            InstalledOnly = installedOnly,
            PartitionStyle = partition,
            FileSystem = fs,
            ClusterSize = cluster,
            ReservedSpaceMb = reservedMb,
            Align4Kb = align4k,
            SecureBoot = secureBoot,
            BootMenu = bootMenu,
            VolumeLabel = label,
            AutoConfirm = autoConfirm,
            DryRun = dryRun,
            JsonOutput = jsonOutput,
            SourceFilePath = sourceFile,
            TargetSubFolder = targetFolder,
            ImagePath = imagePath,
            MenuAlias = menuAlias,
            OrderedImages = orderedImages,
            DefaultImage = defaultImage,
            MenuTimeoutSeconds = timeoutSeconds,
            MenuMode = menuMode,
            UnattendedOsFamily = unattendedOs,
            ComputerName = computerName,
            Username = username,
            Password = password,
            Locale = locale,
            KeyboardLayout = keyboardLayout,
            TimeZone = timeZone,
            ProductKey = productKey,
            BypassWin11Requirements = bypassWin11,
            EnableSsh = enableSsh,
            SkipOobe = skipOobe,
            AutoPartitionDisk = autoPartition,
            CatalogIds = catalogIds,
            CatalogCategory = catalogCategory,
            CatalogInsertPosition = catalogPos,
            VerifySha256 = verifySha256,
            TranslationCode = translationCode,
            OutputFilePath = outputPath,
            IncludeSupportIso = includeSupportIso
        };
    }

    private static ParsedCommand Error(string message, string? lang) => new()
    {
        Kind = CliCommandKind.Error,
        ErrorMessage = message,
        LanguageOverride = lang
    };
}
