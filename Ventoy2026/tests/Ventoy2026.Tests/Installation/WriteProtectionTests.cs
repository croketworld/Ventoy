using System.Text.Json;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;
using Xunit;

namespace Ventoy2026.Tests.Installation;

public sealed class WriteProtectionTests : IDisposable
{
    private const string Installer = @"C:\Ventoy\Ventoy2Disk_X64.exe";
    private const string BeforeDeleting = "[2026/01/01 10:00:00.000] Lock disk for clean ............................. \n";
    private const string Deleting = "[2026/01/01 10:00:01.000] Deleting all partitions ......................... OK\n[2026/01/01 10:00:01.100] Formatting Part1 exFAT ...\n";
    private const string Denied = "[2026/01/01 10:00:01.200] WriteFile error bRet:0 WriteSize:512 dwSize:0 ErrCode:5\n[2026/01/01 10:00:01.300] Formatting Part1 exFAT failed, write error.\n";
    private const string Failed = "[2026/01/01 10:00:02.000] Ventoy_CLI_Install [FAILED]\n[2026/01/01 10:00:02.100] [ERROR] ######### Ventoy CLI FAILED #########\n";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ventoy2026-protection-{Guid.NewGuid():N}");
    private readonly UsbDriveInfo _drive = new() { DevicePath = "7", PhysicalDriveNumber = 7, HardwareId = "usb-1", DriveLetterOrMount = "X:", Name = "Not real", SizeBytes = 1L << 34, IsVentoyInstalled = true };

    public WriteProtectionTests()
    {
        foreach (var file in new[] { "boot/boot.img", "boot/core.img.xz", "ventoy/ventoy.disk.img.xz", "ventoy/version", "Ventoy2Disk.exe", "Ventoy2Disk.sh" })
        {
            var path = Path.Combine(_folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }
    }

    [Theory]
    [InlineData("""{"State":0,"Allowed":[],"IsActive":true,"Others":[]}""", WriteProtectionState.None)]
    [InlineData("""{"State":1,"Allowed":[],"IsActive":true,"Others":[]}""", WriteProtectionState.Blocks)]
    [InlineData("""{"State":3,"Allowed":[],"IsActive":true,"Others":[]}""", WriteProtectionState.Blocks)]
    [InlineData("""{"State":1,"Allowed":[],"IsActive":null,"Others":null}""", WriteProtectionState.Blocks)]
    [InlineData("""{"State":1,"Allowed":["C:\\Other.exe"],"IsActive":true,"Others":[]}""", WriteProtectionState.Blocks)]
    [InlineData("""{"State":1,"Allowed":["N/A: Must be an administrator"],"IsActive":true,"Others":[]}""", WriteProtectionState.Blocks)]
    [InlineData("""{"State":1,"Allowed":["c:\\ventoy\\ventoy2disk_x64.exe"],"IsActive":true,"Others":[]}""", WriteProtectionState.None)]
    [InlineData("""{"State":2,"Allowed":[],"IsActive":true,"Others":[]}""", WriteProtectionState.Audit)]
    [InlineData("""{"State":4,"Allowed":[],"IsActive":true,"Others":null}""", WriteProtectionState.Audit)]
    [InlineData("""{"State":1,"Allowed":[],"IsActive":false,"Others":[]}""", WriteProtectionState.None)]
    [InlineData("""{"State":1,"Allowed":[],"IsActive":false,"Others":["Other"]}""", WriteProtectionState.OtherAntivirus)]
    [InlineData("""{"State":0,"Allowed":[],"IsActive":true,"Others":["Other"]}""", WriteProtectionState.OtherAntivirus)]
    [InlineData("""{"State":0,"Allowed":[],"IsActive":false,"Others":null}""", WriteProtectionState.Unknown)]
    [InlineData("""{"State":null,"Allowed":[],"IsActive":null,"Others":[]}""", WriteProtectionState.Unknown)]
    [InlineData("""{"State":9,"Allowed":[],"IsActive":true,"Others":[]}""", WriteProtectionState.Unknown)]
    [InlineData("null", WriteProtectionState.Unknown)]
    [InlineData("not json", WriteProtectionState.Unknown)]
    [InlineData("", WriteProtectionState.Unknown)]
    public async Task TheProtectionIsRead(string answer, WriteProtectionState expected)
    {
        var runner = new FakeRunner(_ => new ProcessOutcome(0, answer, string.Empty));
        Assert.Equal(expected, (await new WindowsWriteProtectionReader(runner).ReadAsync(Installer)).State);
        var script = Assert.Single(runner.Requests).Arguments[^1];
        Assert.DoesNotContain("Set-Mp", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Add-Mp", script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WhenPowerShellFails_ItIsUnknown() =>
        Assert.Equal(WriteProtectionState.Unknown, (await new WindowsWriteProtectionReader(new FakeRunner(_ => new ProcessOutcome(1, "{}", "x"))).ReadAsync(Installer)).State);

    [Theory]
    [InlineData(AppLanguage.Spanish, "Permitir una aplicación")]
    [InlineData(AppLanguage.English, "Allow an app")]
    public async Task ABlockingProtection_StopsBeforeWriting(AppLanguage language, string step)
    {
        var runner = new FakeRunner(_ => throw new InvalidOperationException());
        var backend = Backend(runner, WriteProtectionState.Blocks, language);
        backend.IsProtectionRiskAccepted = true;
        foreach (var result in new[] { await backend.InstallAsync(Options()), await backend.UpdateAsync(_drive) })
        {
            Assert.Equal(ProtectionQuestion.BlockedExitCode, result.ExitCode);
            Assert.Contains(step, result.Message, StringComparison.Ordinal);
            Assert.Contains(Path.Combine(_folder, "Ventoy2Disk.exe"), result.Message, StringComparison.Ordinal);
        }

        Assert.Empty(runner.Requests);
    }

    [Theory]
    [InlineData(WriteProtectionState.Unknown)]
    [InlineData(WriteProtectionState.OtherAntivirus)]
    public async Task WhatIsNotKnown_NeedsAnAnswer(WriteProtectionState state)
    {
        var runner = Installs("0", string.Empty);
        var backend = Backend(runner, state);
        var asked = new List<string>();

        // The window gets the result of the console program as JSON.
        async Task<OperationResult> RunAsync(bool isAccepted)
        {
            backend.IsProtectionRiskAccepted = isAccepted;
            return JsonSerializer.Deserialize<OperationResult>(JsonSerializer.Serialize(await backend.InstallAsync(Options())))!;
        }

        Assert.False((await ProtectionQuestion.RunAsync(RunAsync, reason => { asked.Add(reason); return false; })).Success);
        Assert.Empty(runner.Requests);
        Assert.True((await ProtectionQuestion.RunAsync(RunAsync, reason => { asked.Add(reason); return true; })).Success);
        Assert.Single(runner.Requests);
        Assert.Equal(2, asked.Count);
        Assert.Equal(state == WriteProtectionState.OtherAntivirus, asked[0].Contains("Brand", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AuditMode_OnlyTells()
    {
        var progress = new ListProgress();
        var result = await Backend(Installs("0", string.Empty), WriteProtectionState.Audit).InstallAsync(Options(), progress);
        Assert.True(result.Success, result.Message);
        Assert.Contains(progress.Reports, report => report.Stage == Text("protection.audit"));
    }

    [Fact]
    public async Task WithoutAReader_OnlyWindowsAsks()
    {
        var runner = new FakeRunner(_ => new ProcessOutcome(1, "x\n", string.Empty));
        ExistingVentoyBackend Create(bool isWindows) => new(new LocalizationService(AppLanguage.English), new FakeDetector(_drive), runner, new VentoyPackage(_folder), isWindows, _ => true);
        Assert.Equal(ProtectionQuestion.ExitCode, (await Create(isWindows: true).InstallAsync(Options())).ExitCode);
        Assert.Empty(runner.Requests);
        Assert.Equal("x", (await Create(isWindows: false).InstallAsync(Options())).Message);
    }

    [Theory]
    [InlineData(BeforeDeleting + Deleting + Denied + Failed, "failure.denied", 5, true)]
    [InlineData(BeforeDeleting + "[x] Failed to write 0 0 19\n" + Failed, "failure.write_protected", 19, false)]
    [InlineData(Deleting + "[x] WriteFile error bRet:0 WriteSize:512 dwSize:0 ErrCode:1167\n" + Failed, "failure.unplugged", 1167, true)]
    [InlineData(Deleting + "[x] WriteFile error bRet:0 WriteSize:512 dwSize:0 ErrCode:1117\n" + Failed, "failure.write_error", 1117, true)]
    [InlineData("[x] Write Boot Image ret:0 dwSize:0 Error:32\n" + Failed, "failure.in_use", 32, false)]
    [InlineData(BeforeDeleting + "[x] Failed to open physical disk\n" + Failed, "failure.in_use", null, false)]
    public async Task TheLogTellsTheReason(string log, string reason, int? code, bool isDriveChanged)
    {
        var install = await Backend(Installs("1", log)).InstallAsync(Options());
        var update = await Backend(Installs("1", log)).UpdateAsync(_drive);

        Assert.StartsWith(Text(reason, code), install.Message, StringComparison.Ordinal);
        Assert.Equal(isDriveChanged, install.Message.Contains(Text("failure.no_partitions"), StringComparison.Ordinal));
        Assert.Equal(isDriveChanged, update.Message.Contains(Text("failure.update_unfinished"), StringComparison.Ordinal));
        Assert.Equal(code == 5, install.Message.Contains(Text("protection.how_to_allow", Path.Combine(_folder, "Ventoy2Disk.exe")), StringComparison.Ordinal));
        Assert.DoesNotContain("WriteFile", install.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutALog_TheDriveMayHaveChanged()
    {
        var result = await Backend(Installs("1", string.Empty)).InstallAsync(Options());
        Assert.StartsWith(Text("install.exit_code", 1), result.Message, StringComparison.Ordinal);
        Assert.EndsWith(Text("failure.no_partitions"), result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheLogIsNotTrusted()
    {
        var log = "[x] [ERROR] \u001b[2J\u202eevil\u0007 " + new string('a', 5000) + "\n[x] WriteFile error ErrCode:99999999999999\n";
        var result = await Backend(Installs("1", log)).InstallAsync(Options());
        Assert.StartsWith("[2Jevil a", result.Message, StringComparison.Ordinal);
        Assert.InRange(result.Message.Length, 1, 200);
        Assert.DoesNotContain(result.Message, letter => char.IsControl(letter) || letter == '\u202e');
    }

    [Fact]
    public async Task OnLinux_AFailureHalfwayTellsHowToRecover()
    {
        var runner = new FakeRunner(_ => new ProcessOutcome(1, "Create partitions on /dev/sdx\nmkexfatfs failed\n", string.Empty));
        var backend = new ExistingVentoyBackend(new LocalizationService(AppLanguage.English), new FakeDetector(_drive), runner, new VentoyPackage(_folder), isWindows: false, _ => true);
        Assert.Equal($"mkexfatfs failed\n\n{Text("failure.no_partitions")}", (await backend.InstallAsync(Options())).Message);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Text(string key, params object?[] values) => new LocalizationService(AppLanguage.English).T(key, values!);

    private InstallOptions Options() => new() { TargetDrive = _drive };

    private FakeRunner Installs(string done, string log) => new(_ =>
    {
        File.WriteAllText(Path.Combine(_folder, "cli_done.txt"), done);
        File.AppendAllText(Path.Combine(_folder, "cli_log.txt"), log);
        return new ProcessOutcome(int.Parse(done, System.Globalization.CultureInfo.InvariantCulture), string.Empty, string.Empty);
    });

    private ExistingVentoyBackend Backend(FakeRunner runner, WriteProtectionState state = WriteProtectionState.None, AppLanguage language = AppLanguage.English) =>
        new(new LocalizationService(language), new FakeDetector(_drive), runner, new VentoyPackage(_folder), isWindows: true, _ => true, new FakeProtection(new WriteProtection(state, "Brand")));
}
