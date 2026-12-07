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
    public bool UpdateAll { get; init; }
    public bool InstalledOnly { get; init; }
    public PartitionStyle PartitionStyle { get; init; } = PartitionStyle.Mbr;
    public FileSystemType FileSystem { get; init; } = FileSystemType.ExFat;
    public ClusterSizeOption ClusterSize { get; init; } = ClusterSizeOption.Default;
    public long ReservedSpaceMb { get; init; }
    public bool Align4Kb { get; init; } = true;
    public bool SecureBoot { get; init; } = true;
    public string VolumeLabel { get; init; } = "Ventoy";
    public bool AutoConfirm { get; init; }
    public bool DryRun { get; init; }
    public bool JsonOutput { get; init; }

    // Phase 2: Bootable images & Ventoy boot menu order
    public string? SourceFilePath { get; init; }
    public string? TargetSubFolder { get; init; }
    public string? ImagePath { get; init; }
    public string? MenuAlias { get; init; }
    public List<string> OrderedImages { get; init; } = [];
    public string? DefaultImage { get; init; }
    public int? MenuTimeoutSeconds { get; init; }
    public VentoyMenuMode? MenuMode { get; init; }

    // Phase 4: Unattended installations (auto_install)
    public UnattendedOsFamily UnattendedOsFamily { get; init; } = UnattendedOsFamily.Windows11;
    public string ComputerName { get; init; } = "CROKET-PC";
    public string Username { get; init; } = "croket";
    public string Password { get; init; } = "ChangeMe2026!";
    public string Locale { get; init; } = "es-ES";
    public string KeyboardLayout { get; init; } = "es";
    public string TimeZone { get; init; } = "Romance Standard Time";
    public string? ProductKey { get; init; }
    public bool BypassWin11Requirements { get; init; } = true;
    public bool EnableSsh { get; init; } = true;
    public bool SkipOobe { get; init; } = true;
    public bool AutoPartitionDisk { get; init; } = true;

    // Phase 5A: Official ISO Catalog
    public List<string> CatalogIds { get; init; } = [];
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
        if (args.Length == 0)
        {
            return new ParsedCommand { Kind = CliCommandKind.Interactive };
        }

        string? lang = null;
        string? drive = null;
        bool updateAll = false;
        bool installedOnly = false;
        var partition = PartitionStyle.Mbr;
        var fs = FileSystemType.ExFat;
        var cluster = ClusterSizeOption.Default;
        long reservedMb = 0;
        bool align4k = true;
        bool secureBoot = true;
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
        string password = "ChangeMe2026!";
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

        var first = args[0].Trim().ToLowerInvariant();
        switch (first)
        {
            case "-h":
            case "--help":
            case "help":
                kind = CliCommandKind.Help;
                startIndex = 1;
                break;
            case "-v":
            case "--version":
            case "version":
                kind = CliCommandKind.Version;
                startIndex = 1;
                break;
            case "list":
                kind = CliCommandKind.List;
                startIndex = 1;
                break;
            case "install":
                kind = CliCommandKind.Install;
                startIndex = 1;
                break;
            case "update":
                kind = CliCommandKind.Update;
                startIndex = 1;
                break;
            case "images":
            case "image":
            {
                if (args.Length < 2)
                {
                    return Error("Missing subcommand for 'images'. Use: list, add, remove.", lang);
                }
                var sub = args[1].Trim().ToLowerInvariant();
                kind = sub switch
                {
                    "list" or "ls" => CliCommandKind.ImagesList,
                    "add" or "copy" => CliCommandKind.ImagesAdd,
                    "remove" or "rm" or "delete" => CliCommandKind.ImagesRemove,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error)
                {
                    return Error($"Unknown 'images' subcommand '{args[1]}'. Use: list, add, remove.", lang);
                }
                startIndex = 2;
                break;
            }
            case "menu":
            {
                if (args.Length < 2)
                {
                    return Error("Missing subcommand for 'menu'. Use: show, order, alias.", lang);
                }
                var sub = args[1].Trim().ToLowerInvariant();
                kind = sub switch
                {
                    "show" or "get" or "view" => CliCommandKind.MenuShow,
                    "order" or "set" or "sort" => CliCommandKind.MenuOrder,
                    "alias" or "rename" => CliCommandKind.MenuAlias,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error)
                {
                    return Error($"Unknown 'menu' subcommand '{args[1]}'. Use: show, order, alias.", lang);
                }
                startIndex = 2;
                break;
            }
            case "unattended":
            case "auto":
            case "auto-install":
            {
                if (args.Length < 2)
                {
                    return Error("Missing subcommand for 'unattended'. Use: list, create, remove.", lang);
                }
                var sub = args[1].Trim().ToLowerInvariant();
                kind = sub switch
                {
                    "list" or "ls" => CliCommandKind.UnattendedList,
                    "create" or "add" or "set" => CliCommandKind.UnattendedCreate,
                    "remove" or "rm" or "delete" => CliCommandKind.UnattendedRemove,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error)
                {
                    return Error($"Unknown 'unattended' subcommand '{args[1]}'. Use: list, create, remove.", lang);
                }
                startIndex = 2;
                break;
            }
            case "catalog":
            case "isos":
            {
                if (args.Length < 2) return Error("Missing subcommand for 'catalog'. Use: list, download.", lang);
                var sub = args[1].Trim().ToLowerInvariant();
                kind = sub switch
                {
                    "list" or "ls" => CliCommandKind.CatalogList,
                    "download" or "dl" or "install" => CliCommandKind.CatalogDownload,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error) return Error($"Unknown 'catalog' subcommand '{args[1]}'. Use: list, download.", lang);
                startIndex = 2;
                break;
            }
            case "lang":
            case "translations":
            {
                if (args.Length < 2) return Error("Missing subcommand for 'lang'. Use: list, import, export.", lang);
                var sub = args[1].Trim().ToLowerInvariant();
                kind = sub switch
                {
                    "list" or "ls" => CliCommandKind.LangList,
                    "import" or "add" => CliCommandKind.LangImport,
                    "export" => CliCommandKind.LangExport,
                    _ => CliCommandKind.Error
                };
                if (kind == CliCommandKind.Error) return Error($"Unknown 'lang' subcommand '{args[1]}'. Use: list, import, export.", lang);
                startIndex = 2;
                break;
            }
            case "repair":
            case "it-repair":
            {
                if (args.Length < 2 || args[1].Trim().ToLowerInvariant() is not ("install" or "add"))
                    return Error("Use 'ventoy2026 repair install --drive <USB> [--include-support]'.", lang);
                kind = CliCommandKind.RepairInstall;
                startIndex = 2;
                break;
            }
            default:
                if (first.StartsWith('-'))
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

            switch (token.ToLowerInvariant())
            {
                case "-h":
                case "--help":
                    return new ParsedCommand { Kind = CliCommandKind.Help, LanguageOverride = lang };

                case "-v":
                case "--version":
                    return new ParsedCommand { Kind = CliCommandKind.Version, LanguageOverride = lang };

                case "--lang":
                case "-l":
                    lang = NextValue();
                    break;

                case "--drive":
                case "-d":
                    drive = NextValue();
                    break;

                case "--all":
                case "-a":
                    updateAll = true;
                    break;

                case "--installed-only":
                    installedOnly = true;
                    break;

                case "--partition":
                case "-p":
                    var pVal = NextValue()?.ToLowerInvariant();
                    if (pVal == "gpt") partition = PartitionStyle.Gpt;
                    else if (pVal == "mbr") partition = PartitionStyle.Mbr;
                    else return Error($"Invalid --partition value '{pVal}'. Use 'mbr' or 'gpt'.", lang);
                    break;

                case "--fs":
                case "-f":
                    var fsVal = NextValue()?.ToLowerInvariant();
                    fs = fsVal switch
                    {
                        "exfat" => FileSystemType.ExFat,
                        "ntfs" => FileSystemType.Ntfs,
                        "fat32" => FileSystemType.Fat32,
                        "udf" => FileSystemType.Udf,
                        "ext4" => FileSystemType.Ext4,
                        "ext3" => FileSystemType.Ext3,
                        "ext2" => FileSystemType.Ext2,
                        "btrfs" => FileSystemType.Btrfs,
                        "xfs" => FileSystemType.Xfs,
                        _ => (FileSystemType)(-1)
                    };
                    if ((int)fs == -1) return Error($"Invalid --fs value '{fsVal}'.", lang);
                    break;

                case "--cluster":
                case "-c":
                    var cVal = NextValue();
                    if (!ClusterSizeOption.TryParse(cVal, out cluster))
                    {
                        return Error($"Invalid --cluster value '{cVal}'. Use 'default', '2kb'..'512kb', or '1mb'..'32mb'.", lang);
                    }
                    break;

                case "--reserve":
                case "-r":
                    var rVal = NextValue();
                    if (!SpaceSizeParser.TryParseToMegabytes(rVal, out reservedMb))
                    {
                        return Error($"Invalid --reserve value '{rVal}'. Examples: '1gb', '512mb'.", lang);
                    }
                    break;

                case "--align4k":
                    var aVal = NextValue()?.ToLowerInvariant();
                    if (aVal is "true" or "1" or "y" or "yes" or "s" or "si") align4k = true;
                    else if (aVal is "false" or "0" or "n" or "no") align4k = false;
                    else return Error($"Invalid --align4k value '{aVal}'. Use 'true' or 'false'.", lang);
                    break;

                case "--no-secure-boot":
                    secureBoot = false;
                    break;

                case "--label":
                    label = NextValue() ?? "Ventoy";
                    break;

                case "--file":
                case "--source":
                    sourceFile = NextValue();
                    break;

                case "--folder":
                case "--dest":
                    targetFolder = NextValue();
                    break;

                case "--image":
                    imagePath = NextValue();
                    break;

                case "--alias":
                    menuAlias = NextValue();
                    break;

                case "--images":
                case "--order":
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

                case "--default":
                case "--default-image":
                    defaultImage = NextValue();
                    break;

                case "--timeout":
                {
                    var tVal = NextValue();
                    if (!int.TryParse(tVal, out var sec) || sec < 0)
                    {
                        return Error($"Invalid --timeout value '{tVal}'. Use a non-negative integer (seconds).", lang);
                    }
                    timeoutSeconds = sec;
                    break;
                }

                case "--mode":
                {
                    var mVal = NextValue()?.ToLowerInvariant();
                    if (mVal is "list" or "listview" or "0") menuMode = VentoyMenuMode.ListView;
                    else if (mVal is "tree" or "treeview" or "1") menuMode = VentoyMenuMode.TreeView;
                    else return Error($"Invalid --mode value '{mVal}'. Use 'list' or 'tree'.", lang);
                    break;
                }

                case "--os":
                {
                    var osVal = NextValue();
                    if (!UnattendedProfile.TryParseOsFamily(osVal, out unattendedOs))
                    {
                        return Error($"Invalid --os value '{osVal}'. Use: win11, win10, ubuntu, debian, fedora.", lang);
                    }
                    break;
                }

                case "--hostname":
                case "--computer":
                    computerName = NextValue() ?? "CROKET-PC";
                    break;

                case "--user":
                case "--username":
                    username = NextValue() ?? "croket";
                    break;

                case "--password":
                case "--pass":
                    password = NextValue() ?? "ChangeMe2026!";
                    break;

                case "--locale":
                    locale = NextValue() ?? "es-ES";
                    break;

                case "--keyboard":
                case "--kb":
                    keyboardLayout = NextValue() ?? "es";
                    break;

                case "--tz":
                case "--timezone":
                    timeZone = NextValue() ?? "Romance Standard Time";
                    break;

                case "--product-key":
                case "--key":
                    productKey = NextValue();
                    break;

                case "--bypass-win11":
                    bypassWin11 = true;
                    break;

                case "--no-bypass-win11":
                    bypassWin11 = false;
                    break;

                case "--ssh":
                    enableSsh = true;
                    break;

                case "--no-ssh":
                    enableSsh = false;
                    break;

                case "--no-skip-oobe":
                    skipOobe = false;
                    break;

                case "--no-auto-partition":
                    autoPartition = false;
                    break;

                case "--ids":
                {
                    var rawIds = NextValue();
                    if (!string.IsNullOrWhiteSpace(rawIds))
                    {
                        foreach (var id in rawIds.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                            catalogIds.Add(id);
                    }
                    break;
                }

                case "--category":
                {
                    var cat = NextValue()?.ToLowerInvariant();
                    catalogCategory = cat switch
                    {
                        "windows" or "win" => IsoCategory.Windows,
                        "linux" or "desktop" or "linuxdesktop" => IsoCategory.LinuxDesktop,
                        "server" or "linuxserver" => IsoCategory.LinuxServer,
                        "rescue" or "it" or "rescueit" => IsoCategory.RescueIT,
                        "croket" or "croketworld" => IsoCategory.CroketWorld,
                        _ => null
                    };
                    break;
                }

                case "--position":
                case "--pos":
                {
                    var pos = NextValue()?.ToLowerInvariant();
                    catalogPos = pos is "top" or "first" or "1" ? IsoInsertPosition.Top : IsoInsertPosition.Bottom;
                    break;
                }

                case "--no-sha256":
                    verifySha256 = false;
                    break;

                case "--code":
                    translationCode = NextValue();
                    break;

                case "--out":
                case "--output":
                    outputPath = NextValue();
                    break;

                case "--include-support":
                    includeSupportIso = true;
                    break;

                case "--yes":
                case "-y":
                    autoConfirm = true;
                    break;

                case "--dry-run":
                    dryRun = true;
                    break;

                case "--json":
                case "--json-progress":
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
            UpdateAll = updateAll,
            InstalledOnly = installedOnly,
            PartitionStyle = partition,
            FileSystem = fs,
            ClusterSize = cluster,
            ReservedSpaceMb = reservedMb,
            Align4Kb = align4k,
            SecureBoot = secureBoot,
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
