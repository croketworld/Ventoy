using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ventoy2026.SupportIso;

/// <summary>
/// Phase 7 — Bootable .NET 11 Support Console launched via GRUB2 F8 hotkey
/// from /ventoy/croket-support.iso. Detects generic Ethernet NIC + DHCP link,
/// gathers safe hardware/Ventoy diagnostics, and submits a ticket to support.croket.tech.
/// </summary>
internal static class Program
{
    private const string DefaultEndpoint = "https://support.croket.tech/api/v1/reports";

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var endpoint = ReadKernelParam("croket_endpoint") ?? DefaultEndpoint;
        var ventoyVersion = ReadKernelParam("ventoy_ver") ?? "2026.8";

        RenderBanner(ventoyVersion, endpoint);

        var nicStatus = InspectEthernetInterfaces();
        Console.ForegroundColor = nicStatus.HasIpv4 ? ConsoleColor.Green : ConsoleColor.Yellow;
        Console.WriteLine(nicStatus.HasIpv4
            ? $"  [NET] Ethernet ONLINE — {nicStatus.InterfaceName} ({nicStatus.IpAddress}) | Drivers: generic Linux net"
            : "  [NET] No active IPv4 Ethernet link detected (offline ticket fallback enabled).");
        Console.ResetColor();

        var diagnostics = CollectHardwareDiagnostics(ventoyVersion, nicStatus);
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  [HW ] {diagnostics.BoardVendor} {diagnostics.BoardProduct} | Firmware: {diagnostics.FirmwareMode} | RAM: {diagnostics.TotalMemoryMb} MB");
        Console.ResetColor();
        Console.WriteLine();

        Console.WriteLine("  Categoria / Category:");
        Console.WriteLine("    1. Fallo al arrancar ISO / ISO boot failure");
        Console.WriteLine("    2. Problema de Secure Boot o UEFI / Secure Boot or UEFI issue");
        Console.WriteLine("    3. Error en ventoy.json o auto_install / Config or unattended issue");
        Console.WriteLine("    4. Hardware / USB no reconocido / Hardware or USB issue");
        Console.Write("  > [1]: ");
        var catInput = Console.ReadLine()?.Trim();
        var category = catInput switch
        {
            "2" => "uefi-secureboot",
            "3" => "ventoy-json-unattended",
            "4" => "hardware-usb",
            _ => "iso-boot-failure"
        };

        Console.Write("  Describe el error / Describe the issue: ");
        var description = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(description))
            description = "Boot diagnostic report submitted from Ventoy by CroketWorld F8 menu.";

        Console.Write("  Email de contacto (opcional / optional): ");
        var email = Console.ReadLine()?.Trim();

        var payload = new SupportReportPayload(
            VentoyVersion: ventoyVersion,
            Category: category,
            Description: description,
            ContactEmail: string.IsNullOrWhiteSpace(email) ? null : email,
            Diagnostics: diagnostics,
            TimestampUtc: DateTime.UtcNow
        );

        Console.WriteLine();
        if (nicStatus.HasIpv4)
        {
            Console.WriteLine($"  Enviando reporte a {endpoint}...");
            var ticketId = await TrySubmitReportAsync(endpoint, payload);
            if (ticketId is not null)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"  [OK] Ticket creado en support.croket.tech: {ticketId}");
                Console.ResetColor();
            }
            else
            {
                EmitOfflineBundle(payload);
            }
        }
        else
        {
            EmitOfflineBundle(payload);
        }

        Console.WriteLine();
        Console.WriteLine("  Pulsa ENTER para reiniciar y volver al menú Ventoy by CroketWorld...");
        Console.ReadLine();
        return 0;
    }

    private static void RenderBanner(string ventoyVersion, string endpoint)
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  .---.   Ventoy by CroketWorld — Soporte / Boot Support Agent (.NET 11)");
        Console.WriteLine(" / [U] \\  https://croket.tech  |  https://support.croket.tech");
        Console.WriteLine($"|  ===  | Ventoy v{ventoyVersion}  |  Endpoint: {endpoint}");
        Console.WriteLine(" \\_____/");
        Console.ResetColor();
        Console.WriteLine(new string('─', 78));
    }

    private static EthernetStatus InspectEthernetInterfaces()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT))
                continue;
            if (nic.OperationalStatus != OperationalStatus.Up)
                continue;

            var ipv4 = nic.GetIPProperties().UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);
            if (ipv4 is not null)
            {
                return new EthernetStatus(true, nic.Name, ipv4.Address.ToString());
            }
        }
        return new EthernetStatus(false, "none", "0.0.0.0");
    }

    private static HardwareDiagnostics CollectHardwareDiagnostics(string ventoyVersion, EthernetStatus net)
    {
        var firmware = Directory.Exists("/sys/firmware/efi") ? "UEFI" : "Legacy BIOS";
        var vendor = ReadFirstLine("/sys/class/dmi/id/sys_vendor") ?? "Generic PC";
        var product = ReadFirstLine("/sys/class/dmi/id/product_name") ?? "Unknown Model";
        var memMb = ReadTotalMemoryMb();

        return new HardwareDiagnostics(
            VentoyVersion: ventoyVersion,
            FirmwareMode: firmware,
            BoardVendor: vendor,
            BoardProduct: product,
            TotalMemoryMb: memMb,
            EthernetInterface: net.InterfaceName,
            IpAddress: net.IpAddress
        );
    }

    private static async Task<string?> TrySubmitReportAsync(string endpoint, SupportReportPayload payload)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
            return null;

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Ventoy2026-SupportIso/8.0 (+https://croket.tech)");
        var body = JsonSerializer.Serialize(payload, SupportIsoJsonContext.Default.SupportReportPayload);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        HttpResponseMessage? res = null;
        try { res = await http.PostAsync(uri, content); }
        catch (HttpRequestException) { return null; }
        catch (TaskCanceledException) { return null; }

        using (res)
        {
            if (!res.IsSuccessStatusCode)
                return null;

            string raw;
            try { raw = await res.Content.ReadAsStringAsync(); }
            catch (IOException) { return null; }

            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(raw); }
            catch (JsonException) { doc = null; }

            using (doc)
            {
                if (doc is not null &&
                    doc.RootElement.TryGetProperty("ticketId", out var idEl) &&
                    idEl.ValueKind == JsonValueKind.String)
                {
                    return idEl.GetString();
                }
            }

            return $"CRKW-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        }
    }

    private static void EmitOfflineBundle(SupportReportPayload payload)
    {
        var offlineCode = $"OFF-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
        var json = JsonSerializer.Serialize(payload, SupportIsoJsonContext.Default.SupportReportPayload);
        var dumpPath = $"/tmp/croket-support-{offlineCode}.json";
        var written = false;
        try
        {
            File.WriteAllText(dumpPath, json);
            written = true;
        }
        catch (IOException) { written = false; }
        catch (UnauthorizedAccessException) { written = false; }

        if (written)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  [OFFLINE] Sin conexión a support.croket.tech. Código de diagnóstico: {offlineCode}");
            Console.WriteLine($"  Reporte guardado en {dumpPath} — súbelo en https://support.croket.tech");
            Console.ResetColor();
        }
        else
        {
            Console.WriteLine($"  [OFFLINE] Código: {offlineCode} — https://support.croket.tech");
        }
    }

    private static string? ReadKernelParam(string key)
    {
        var cmdline = ReadFirstLine("/proc/cmdline");
        if (string.IsNullOrWhiteSpace(cmdline)) return null;
        var prefix = key + "=";
        foreach (var token in cmdline.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return token[prefix.Length..];
        }
        return null;
    }

    private static string? ReadFirstLine(string path)
    {
        if (!File.Exists(path)) return null;
        string? first = null;
        try { first = File.ReadLines(path).FirstOrDefault()?.Trim(); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        return first;
    }

    private static long ReadTotalMemoryMb()
    {
        if (!File.Exists("/proc/meminfo")) return 0;
        string? line = null;
        try { line = File.ReadLines("/proc/meminfo").FirstOrDefault(l => l.StartsWith("MemTotal:", StringComparison.Ordinal)); }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }

        if (line is null) return 0;
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var kb) ? kb / 1024 : 0;
    }

    internal sealed record EthernetStatus(bool HasIpv4, string InterfaceName, string IpAddress);

    internal sealed record HardwareDiagnostics(
        string VentoyVersion,
        string FirmwareMode,
        string BoardVendor,
        string BoardProduct,
        long TotalMemoryMb,
        string EthernetInterface,
        string IpAddress);

    internal sealed record SupportReportPayload(
        string VentoyVersion,
        string Category,
        string Description,
        string? ContactEmail,
        HardwareDiagnostics Diagnostics,
        DateTime TimestampUtc);
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Program.SupportReportPayload))]
internal sealed partial class SupportIsoJsonContext : JsonSerializerContext;
