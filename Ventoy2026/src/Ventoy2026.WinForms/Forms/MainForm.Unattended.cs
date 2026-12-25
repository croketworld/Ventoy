using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private List<BootImageInfo> _unattendedDriveImages = [];
    private List<UnattendedAssignment> _currentAssignments = [];

    private void WireUnattendedEvents()
    {
        _cmbUnattendedDrive.SelectedIndexChanged += async (_, _) => await LoadUnattendedDriveStateAsync();
        _cmbUnattendedOs.SelectedIndexChanged += (_, _) => UpdateUnattendedOsToggles();
        _btnUnattendedCreate.Click += async (_, _) => await RunCreateUnattendedAsync();
        _btnUnattendedPreview.Click += (_, _) => ShowGeneratedUnattendedPreview();
        _btnUnattendedRemove.Click += async (_, _) => await RunRemoveUnattendedAsync();
    }

    private void BindUnattendedDrives()
    {
        var previousIndex = _cmbUnattendedDrive.SelectedIndex;
        var installed = GetInstalledDrives();
        var tag = _loc.T("drive.installed_tag");

        _cmbUnattendedDrive.Items.Clear();
        foreach (var drive in installed)
        {
            _cmbUnattendedDrive.Items.Add(drive.GetDisplayLabel(tag));
        }

        if (_cmbUnattendedDrive.Items.Count > 0)
        {
            _cmbUnattendedDrive.SelectedIndex = Math.Clamp(previousIndex, 0, _cmbUnattendedDrive.Items.Count - 1);
        }

        UpdateUnattendedOsToggles();
    }

    private UsbDriveInfo? GetSelectedUnattendedDrive()
    {
        var installed = GetInstalledDrives();
        return _cmbUnattendedDrive.SelectedIndex >= 0 && _cmbUnattendedDrive.SelectedIndex < installed.Count
            ? installed[_cmbUnattendedDrive.SelectedIndex]
            : null;
    }

    private void UpdateUnattendedOsToggles()
    {
        var family = GetSelectedUnattendedFamily();
        var isWindows = family is UnattendedOsFamily.Windows11 or UnattendedOsFamily.Windows10;
        _txtUnattendedKey.Enabled = isWindows;
        _chkBypassWin11.Enabled = family == UnattendedOsFamily.Windows11;
        _chkEnableSsh.Enabled = !isWindows;
    }

    private UnattendedOsFamily GetSelectedUnattendedFamily() =>
        _cmbUnattendedOs.SelectedIndex switch
        {
            1 => UnattendedOsFamily.Windows10,
            2 => UnattendedOsFamily.UbuntuAutoinstall,
            3 => UnattendedOsFamily.DebianPreseed,
            4 => UnattendedOsFamily.FedoraKickstart,
            _ => UnattendedOsFamily.Windows11
        };

    private async Task LoadUnattendedDriveStateAsync()
    {
        var drive = GetSelectedUnattendedDrive();
        _cmbUnattendedIso.Items.Clear();
        _lvUnattended.Items.Clear();

        if (drive is null)
        {
            _unattendedDriveImages = [];
            _currentAssignments = [];
            return;
        }

        var images = await ReadOrWarnAsync(_cli.ListImagesAsync(drive.DriveLetterOrMount, CurrentLocaleCode, SetLastCommand));
        _unattendedDriveImages = [.. images];

        foreach (var img in _unattendedDriveImages)
        {
            _cmbUnattendedIso.Items.Add(img.RelativePath);
        }
        if (_cmbUnattendedIso.Items.Count > 0)
        {
            _cmbUnattendedIso.SelectedIndex = 0;
        }

        var assignments = await ReadOrWarnAsync(_cli.ListUnattendedAsync(drive.DriveLetterOrMount, CurrentLocaleCode, SetLastCommand));
        _currentAssignments = [.. assignments];

        foreach (var entry in _currentAssignments)
        {
            var item = new ListViewItem(entry.Image) { Tag = entry };
            item.SubItems.Add(string.Join(", ", entry.Templates));
            item.SubItems.Add($"{entry.Timeout}s");
            _lvUnattended.Items.Add(item);
        }
    }

    private UnattendedProfile BuildProfileFromForm()
    {
        var targetIso = _cmbUnattendedIso.SelectedIndex >= 0 && _cmbUnattendedIso.SelectedIndex < _unattendedDriveImages.Count
            ? _unattendedDriveImages[_cmbUnattendedIso.SelectedIndex].RelativePath
            : "/Windows11_24H2.iso";

        return new UnattendedProfile
        {
            TargetImagePath = targetIso,
            OsFamily = GetSelectedUnattendedFamily(),
            ComputerName = string.IsNullOrWhiteSpace(_txtUnattendedHost.Text) ? "CROKET-PC" : _txtUnattendedHost.Text.Trim(),
            Username = string.IsNullOrWhiteSpace(_txtUnattendedUser.Text) ? "croket" : _txtUnattendedUser.Text.Trim(),
            Password = string.IsNullOrWhiteSpace(_txtUnattendedPass.Text) ? string.Empty : _txtUnattendedPass.Text,
            Locale = string.IsNullOrWhiteSpace(_txtUnattendedLocale.Text) ? "es-ES" : _txtUnattendedLocale.Text.Trim(),
            KeyboardLayout = string.IsNullOrWhiteSpace(_txtUnattendedKb.Text) ? "es" : _txtUnattendedKb.Text.Trim(),
            ProductKey = string.IsNullOrWhiteSpace(_txtUnattendedKey.Text) ? null : _txtUnattendedKey.Text.Trim(),
            BypassWin11Requirements = _chkBypassWin11.Checked,
            EnableSsh = _chkEnableSsh.Checked
        };
    }

    private void ShowGeneratedUnattendedPreview()
    {
        var profile = BuildProfileFromForm();
        if (UnattendedPassword.IsPubliclyKnown(profile.Password))
        {
            ShowOperationOutcome(OperationResult.Fail(_loc.T("unattended.error.known_password")));
            return;
        }
        if (profile.Password.Length == 0)
        {
            // The real one is generated, and shown once, when the installation is created.
            profile = profile with { Password = IsEs ? "SE-GENERA-AL-CREAR" : "GENERATED-ON-CREATE" };
        }

        var generator = new UnattendedService(_loc);
        var content = generator.GenerateScriptContent(profile);

        using var preview = new ScriptPreviewForm(
            profile.GetDefaultScriptFileName(),
            $"{profile.OsFamily} → {profile.TargetImagePath}",
            content,
            IsEs);
        preview.ShowDialog(this);
    }

    private async Task RunCreateUnattendedAsync()
    {
        var drive = GetSelectedUnattendedDrive();
        if (drive is null || _cmbUnattendedIso.SelectedIndex < 0)
        {
            MessageBox.Show(
                this,
                IsEs ? "Selecciona un pendrive Ventoy y una imagen ISO." : "Select a Ventoy USB drive and an ISO image.",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var profile = BuildProfileFromForm();
        await RunBusyAsync(
            IsEs ? "Generando plantilla desatendida..." : "Generating unattended template...",
            () => ExecuteCreateUnattendedCoreAsync(drive, profile));
    }

    private async Task ExecuteCreateUnattendedCoreAsync(UsbDriveInfo drive, UnattendedProfile profile)
    {
        var res = await _cli.CreateUnattendedAsync(
            drive.DriveLetterOrMount,
            profile,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadUnattendedDriveStateAsync();
    }

    private async Task RunRemoveUnattendedAsync()
    {
        var drive = GetSelectedUnattendedDrive();
        if (drive is null ||
            _lvUnattended.SelectedItems.Count == 0 ||
            _lvUnattended.SelectedItems[0].Tag is not UnattendedAssignment assignment)
        {
            return;
        }

        await RunBusyAsync(
            IsEs ? "Eliminando asignación desatendida..." : "Removing unattended assignment...",
            () => ExecuteRemoveUnattendedCoreAsync(drive, assignment.Image));
    }

    private async Task ExecuteRemoveUnattendedCoreAsync(UsbDriveInfo drive, string imagePath)
    {
        var res = await _cli.RemoveUnattendedAsync(
            drive.DriveLetterOrMount,
            imagePath,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadUnattendedDriveStateAsync();
    }
}
