using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private void WireUpdateEvents()
    {
        _btnUpdateSelected.Click += async (_, _) => await RunUpdateSelectedAsync();
        _btnUpdateAll.Click += async (_, _) => await RunUpdateAllAsync();
    }

    private void BindUpdateDrives()
    {
        var installed = GetInstalledDrives();
        _lvUpdateDrives.Items.Clear();

        foreach (var drive in installed)
        {
            var item = new ListViewItem(drive.DriveLetterOrMount) { Tag = drive };
            item.SubItems.Add(drive.Name);
            item.SubItems.Add(drive.FormattedSize);
            item.SubItems.Add(drive.InstalledVentoyVersion is null ? (IsEs ? "Instalado" : "Installed") : $"v{drive.InstalledVentoyVersion}");
            item.SubItems.Add(drive.ExistingPartitionStyle?.ToString().ToUpperInvariant() ?? "MBR");
            _lvUpdateDrives.Items.Add(item);
        }

        // "Update all" is strictly shown only when more than one Ventoy USB drive is connected
        _btnUpdateAll.Visible = installed.Count > 1;
        _btnUpdateSelected.Enabled = installed.Count > 0;
    }

    private async Task RunUpdateSelectedAsync()
    {
        if (_lvUpdateDrives.SelectedItems.Count == 0 ||
            _lvUpdateDrives.SelectedItems[0].Tag is not UsbDriveInfo drive)
        {
            MessageBox.Show(this, _loc.T("update.select_hint"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        await RunBusyAsync(
            _loc.T("update.running", drive.DriveLetterOrMount),
            () => ExecuteUpdateCoreAsync(drive.DriveLetterOrMount, updateAll: false));
    }

    private async Task RunUpdateAllAsync()
    {
        var count = GetInstalledDrives().Count;
        if (count <= 1)
        {
            return;
        }

        await RunBusyAsync(
            _loc.T("update.running_all", count, 1, count, "ALL"),
            () => ExecuteUpdateCoreAsync(driveLetter: null, updateAll: true));
    }

    private async Task ExecuteUpdateCoreAsync(string? driveLetter, bool updateAll)
    {
        var result = await ProtectionQuestion.RunAsync(
            accepted => _cli.UpdateAsync(
                driveLetter,
                updateAll,
                _chkDryRun.Checked,
                accepted,
                CurrentLocaleCode,
                CreateUiProgress(),
                SetLastCommand),
            ConfirmProtectionRisk);

        ShowOperationOutcome(result);
        await RefreshDrivesAndTabsAsync();
    }
}
