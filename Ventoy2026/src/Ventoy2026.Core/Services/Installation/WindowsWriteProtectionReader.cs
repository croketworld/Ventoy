using System.Text.Json;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>
/// Reads Controlled folder access of Microsoft Defender and the other antivirus. That protection lets the installer
/// open the drive and delete its partitions, and then refuses every write.
/// </summary>
/// <param name="runner">Runs the programs.</param>
public sealed class WindowsWriteProtectionReader(IProcessRunner runner) : IWriteProtectionReader
{
    private const string Script = """
        $ErrorActionPreference = 'Stop'
        [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
        $state = $null; $allowed = @(); $isActive = $null; $others = $null
        try {
            $preference = Get-MpPreference
            $state = [int]$preference.EnableControlledFolderAccess
            $allowed = @($preference.ControlledFolderAccessAllowedApplications | Where-Object { $_ } | ForEach-Object { [string]$_ })
        } catch { }
        try {
            $status = Get-MpComputerStatus
            $isActive = $status.AMRunningMode -eq 'Normal' -and [bool]$status.RealTimeProtectionEnabled
        } catch { }
        try {
            $others = @(Get-CimInstance -Namespace root/SecurityCenter2 -ClassName AntiVirusProduct |
                Where-Object { $_.pathToSignedProductExe -notlike 'windowsdefender:*' -and ($_.productState -band 0x1000) } |
                ForEach-Object { [string]$_.displayName })
        } catch { }
        ConvertTo-Json -Compress -InputObject ([PSCustomObject]@{ State = $state; Allowed = $allowed; IsActive = $isActive; Others = $others })
        """;

    /// <inheritdoc />
    public async Task<WriteProtection> ReadAsync(string installer)
    {
        var program = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        var outcome = await runner.RunAsync(new ProcessRequest(program, ["-NoProfile", "-NonInteractive", "-Command", Script])).ConfigureAwait(false);
        if (outcome.ExitCode != 0)
        {
            return new WriteProtection(WriteProtectionState.Unknown);
        }

        try
        {
            return Decide(JsonSerializer.Deserialize<Answer>(outcome.Output) ?? new Answer(State: null, Allowed: null, IsActive: null, Others: null), installer);
        }
        catch (JsonException)
        {
            return new WriteProtection(WriteProtectionState.Unknown);
        }
    }

    private static WriteProtection Decide(Answer answer, string installer)
    {
        // 0 off, 1 on, 2 audit, 3 on only for disks, 4 audit only for disks.
        var isAllowed = answer.Allowed?.Contains(installer, StringComparer.OrdinalIgnoreCase) == true;
        if (answer is { State: 1 or 3, IsActive: not false } && !isAllowed)
        {
            return new WriteProtection(WriteProtectionState.Blocks);
        }

        if (answer.Others is [var other, ..])
        {
            return new WriteProtection(WriteProtectionState.OtherAntivirus, PlainText.Clean(other ?? string.Empty));
        }

        return new WriteProtection(answer switch
        {
            { State: null or < 0 or > 4 } or { IsActive: null } => WriteProtectionState.Unknown,
            { IsActive: false, Others: null } => WriteProtectionState.Unknown,
            { IsActive: true, State: 2 or 4 } => WriteProtectionState.Audit,
            _ => WriteProtectionState.None
        });
    }

    private sealed record Answer(int? State, string?[]? Allowed, bool? IsActive, string?[]? Others);
}
