using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private void WireInstallEvents()
    {
        // The installer for Windows does not let anybody choose these two.
        _cmbCluster.Enabled = false;
        _chkAlign4K.Enabled = false;
        _cmbInstallDrive.SelectedIndexChanged += (_, _) => UpdateInstallCommandPreview();
        _cmbPartition.SelectedIndexChanged += (_, _) => UpdateInstallCommandPreview();
        _cmbFileSystem.SelectedIndexChanged += (_, _) => UpdateInstallCommandPreview();
        _cmbCluster.SelectedIndexChanged += (_, _) => UpdateInstallCommandPreview();
        _chkReserveSpace.CheckedChanged += (_, _) =>
        {
            _txtReserveSize.Enabled = _chkReserveSpace.Checked;
            UpdateInstallCommandPreview();
        };
        _txtReserveSize.TextChanged += (_, _) => UpdateInstallCommandPreview();
        _chkAlign4K.CheckedChanged += (_, _) => UpdateInstallCommandPreview();
        _chkDryRun.CheckedChanged += (_, _) => UpdateInstallCommandPreview();
        _btnInstallRun.Click += async (_, _) => await RunInstallAsync();
    }

    private void BindInstallDrives()
    {
        var previousIndex = _cmbInstallDrive.SelectedIndex;
        var installedTag = _loc.T("drive.installed_tag");

        _cmbInstallDrive.Items.Clear();
        foreach (var drive in _allDrives)
        {
            _cmbInstallDrive.Items.Add(drive.GetDisplayLabel(installedTag));
        }

        if (_cmbInstallDrive.Items.Count > 0)
        {
            _cmbInstallDrive.SelectedIndex = Math.Clamp(previousIndex, 0, _cmbInstallDrive.Items.Count - 1);
        }

        UpdateInstallCommandPreview();
    }

    private UsbDriveInfo? GetSelectedInstallDrive() =>
        _cmbInstallDrive.SelectedIndex >= 0 && _cmbInstallDrive.SelectedIndex < _allDrives.Count
            ? _allDrives[_cmbInstallDrive.SelectedIndex]
            : null;

    private string GetSelectedPartitionToken() =>
        _cmbPartition.SelectedIndex == 1 ? "gpt" : "mbr";

    private string GetSelectedFileSystemToken() =>
        _cmbFileSystem.SelectedIndex switch
        {
            1 => "ntfs",
            2 => "fat32",
            3 => "udf",
            _ => "exfat"
        };

    private string GetSelectedClusterKey() =>
        _cmbCluster.SelectedIndex >= 0 && _cmbCluster.SelectedIndex < ClusterSizeOption.All.Count
            ? ClusterSizeOption.All[_cmbCluster.SelectedIndex].Key
            : "default";

    private void UpdateInstallCommandPreview()
    {
        var drive = GetSelectedInstallDrive();
        var target = drive?.DriveLetterOrMount ?? "E:";
        var reserve = _chkReserveSpace.Checked && !string.IsNullOrWhiteSpace(_txtReserveSize.Text)
            ? $" --reserve {_txtReserveSize.Text.Trim()}"
            : string.Empty;
        var dryFlag = _chkDryRun.Checked ? " --dry-run" : string.Empty;

        _lblInstallPreview.Text =
            $"ventoy2026 install --drive {target} --partition {GetSelectedPartitionToken()} " +
            $"--fs {GetSelectedFileSystemToken()} --cluster {GetSelectedClusterKey()}{reserve} " +
            $"--align4k {(_chkAlign4K.Checked ? "true" : "false")} --yes{dryFlag}";
    }

    private async Task RunInstallAsync()
    {
        var drive = GetSelectedInstallDrive();
        if (drive is null)
        {
            MessageBox.Show(this, _loc.T("drive.none_found"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!HardwareIdentity.HasUniqueId(drive.HardwareId))
        {
            MessageBox.Show(this, _loc.T("drive.unidentified", drive.DriveLetterOrMount), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string? reserveArg = null;
        if (_chkReserveSpace.Checked)
        {
            if (!SpaceSizeParser.TryParseToMegabytes(_txtReserveSize.Text, out _))
            {
                MessageBox.Show(this, _loc.T("install.reserve.invalid"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            reserveArg = _txtReserveSize.Text.Trim();
        }

        if (!ConfirmDestructiveInstallTwice(drive) || !ConfirmDriveWithoutSerial(drive))
        {
            return;
        }

        await RunBusyAsync(
            _loc.T("install.running", drive.DriveLetterOrMount),
            () => ExecuteInstallCoreAsync(drive, reserveArg));
    }

    private async Task ExecuteInstallCoreAsync(UsbDriveInfo drive, string? reserveArg)
    {
        var result = await ProtectionQuestion.RunAsync(
            accepted => _cli.InstallAsync(
                drive,
                GetSelectedPartitionToken(),
                GetSelectedFileSystemToken(),
                GetSelectedClusterKey(),
                reserveArg,
                _chkAlign4K.Checked,
                _chkDryRun.Checked,
                accepted,
                CurrentLocaleCode,
                CreateUiProgress(),
                SetLastCommand),
            ConfirmProtectionRisk);

        ShowOperationOutcome(result);
        await RefreshDrivesAndTabsAsync();
    }

    /// <summary>Asks whether to write without knowing if a protection will stop the installer.</summary>
    private bool ConfirmProtectionRisk(string reason) =>
        MessageBox.Show(
            this,
            $"{reason}\n\n{_loc.T("protection.continue_window")}",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private bool ConfirmDestructiveInstallTwice(UsbDriveInfo drive)
    {
        var first = MessageBox.Show(
            this,
            _loc.T("install.confirm1", drive.DriveLetterOrMount),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (first != DialogResult.Yes)
        {
            return false;
        }

        var second = MessageBox.Show(
            this,
            _loc.T("install.confirm2", drive.DriveLetterOrMount),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Exclamation,
            MessageBoxDefaultButton.Button2);

        return second == DialogResult.Yes;
    }

    /// <summary>Asks apart for a drive that cannot be told from another one of the same model.</summary>
    private bool ConfirmDriveWithoutSerial(UsbDriveInfo drive) =>
        HardwareIdentity.HasSerial(drive.HardwareId)
        || MessageBox.Show(
            this,
            _loc.T("install.confirm_no_serial", drive.DriveLetterOrMount, drive.Name, drive.FormattedSize),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
}
