using System.Globalization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private List<BootImageInfo> _currentImages = [];
    private string? _selectedDefaultImagePath;

    private void WireImagesEvents()
    {
        _cmbImagesDrive.SelectedIndexChanged += async (_, _) => await LoadSelectedImagesDriveAsync();
        _btnAddImage.Click += async (_, _) => await RunAddImageAsync();
        _btnMoveUp.Click += (_, _) => MoveSelectedImage(-1);
        _btnMoveDown.Click += (_, _) => MoveSelectedImage(+1);
        _btnMoveTop.Click += (_, _) => MoveSelectedImageToTop();
        _btnSetDefault.Click += (_, _) => MarkSelectedImageAsDefault();
        _btnEditAlias.Click += async (_, _) => await RunEditAliasAsync();
        _btnRemoveImage.Click += async (_, _) => await RunRemoveImageAsync();
        _btnSaveOrder.Click += async (_, _) => await RunSaveOrderAsync();
        _btnPreviewJson.Click += async (_, _) => await RunPreviewVentoyJsonAsync();
    }

    private void BindImagesDrives()
    {
        var previousIndex = _cmbImagesDrive.SelectedIndex;
        var installed = GetInstalledDrives();
        var tag = _loc.T("drive.installed_tag");

        _cmbImagesDrive.Items.Clear();
        foreach (var drive in installed)
        {
            _cmbImagesDrive.Items.Add(drive.GetDisplayLabel(tag));
        }

        if (_cmbImagesDrive.Items.Count > 0)
        {
            _cmbImagesDrive.SelectedIndex = Math.Clamp(previousIndex, 0, _cmbImagesDrive.Items.Count - 1);
        }
    }

    private UsbDriveInfo? GetSelectedImagesDrive()
    {
        var installed = GetInstalledDrives();
        return _cmbImagesDrive.SelectedIndex >= 0 && _cmbImagesDrive.SelectedIndex < installed.Count
            ? installed[_cmbImagesDrive.SelectedIndex]
            : null;
    }

    private async Task LoadSelectedImagesDriveAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null)
        {
            _currentImages = [];
            RenderImagesList();
            return;
        }

        var images = await ReadOrWarnAsync(_cli.ListImagesAsync(drive.DriveLetterOrMount, CurrentLocaleCode, SetLastCommand));
        _currentImages = [.. images];
        _selectedDefaultImagePath = _currentImages.FirstOrDefault(i => i.IsDefault)?.RelativePath;
        RenderImagesList();
    }

    private void RenderImagesList()
    {
        _lvImages.Items.Clear();
        for (var i = 0; i < _currentImages.Count; i++)
        {
            var img = _currentImages[i];
            var isDef = string.Equals(img.RelativePath, _selectedDefaultImagePath, StringComparison.OrdinalIgnoreCase);

            var item = new ListViewItem((i + 1).ToString(CultureInfo.InvariantCulture)) { Tag = img };
            item.SubItems.Add(img.RelativePath);
            item.SubItems.Add(img.Alias ?? string.Empty);
            item.SubItems.Add(img.FormattedSize);
            item.SubItems.Add(isDef ? "★" : string.Empty);
            _lvImages.Items.Add(item);
        }
    }

    private int GetSelectedImageIndex() =>
        _lvImages.SelectedIndices.Count > 0 ? _lvImages.SelectedIndices[0] : -1;

    private void MoveSelectedImage(int delta)
    {
        var idx = GetSelectedImageIndex();
        var target = idx + delta;
        if (idx < 0 || target < 0 || target >= _currentImages.Count)
        {
            return;
        }

        (_currentImages[idx], _currentImages[target]) = (_currentImages[target], _currentImages[idx]);
        RenderImagesList();
        _lvImages.Items[target].Selected = true;
    }

    private void MoveSelectedImageToTop()
    {
        var idx = GetSelectedImageIndex();
        if (idx <= 0)
        {
            return;
        }

        var item = _currentImages[idx];
        _currentImages.RemoveAt(idx);
        _currentImages.Insert(0, item);
        RenderImagesList();
        _lvImages.Items[0].Selected = true;
    }

    private void MarkSelectedImageAsDefault()
    {
        var idx = GetSelectedImageIndex();
        if (idx < 0)
        {
            return;
        }

        _selectedDefaultImagePath = _currentImages[idx].RelativePath;
        RenderImagesList();
        _lvImages.Items[idx].Selected = true;
    }

    private async Task RunAddImageAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = _loc.T("images.hub.add"),
            Filter = "Bootable Images (*.iso;*.wim;*.img;*.vhd;*.vhdx;*.efi)|*.iso;*.wim;*.img;*.vhd;*.vhdx;*.efi|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await RunBusyAsync(
            _loc.T("images.add.running", drive.DriveLetterOrMount),
            () => ExecuteAddImageCoreAsync(drive, dialog.FileName));
    }

    private async Task ExecuteAddImageCoreAsync(UsbDriveInfo drive, string filePath)
    {
        var res = await _cli.AddImageAsync(
            drive.DriveLetterOrMount,
            filePath,
            targetSubFolder: "ISO",
            menuAlias: null,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            CreateUiProgress(),
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadSelectedImagesDriveAsync();
    }

    private async Task RunEditAliasAsync()
    {
        var drive = GetSelectedImagesDrive();
        var idx = GetSelectedImageIndex();
        if (drive is null || idx < 0)
        {
            return;
        }

        var img = _currentImages[idx];
        using var prompt = new AliasPromptForm(
            IsEs ? "Editar alias en menú Ventoy" : "Edit Ventoy menu alias",
            _loc.T("menu_order.alias_prompt", img.RelativePath),
            img.Alias ?? string.Empty,
            IsEs);

        if (await prompt.ShowDialogAsync(this) != DialogResult.OK)
        {
            return;
        }

        await RunBusyAsync(
            _loc.T("images.progress.updating_json"),
            () => ExecuteSetAliasCoreAsync(drive, img.RelativePath, prompt.EnteredValue));
    }

    private async Task ExecuteSetAliasCoreAsync(UsbDriveInfo drive, string imagePath, string alias)
    {
        var res = await _cli.SetImageAliasAsync(
            drive.DriveLetterOrMount,
            imagePath,
            alias,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadSelectedImagesDriveAsync();
    }

    private async Task RunRemoveImageAsync()
    {
        var drive = GetSelectedImagesDrive();
        var idx = GetSelectedImageIndex();
        if (drive is null || idx < 0)
        {
            return;
        }

        var img = _currentImages[idx];
        var confirm = MessageBox.Show(
            this,
            _loc.T("images.remove.confirm", img.RelativePath),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        await RunBusyAsync(
            IsEs ? "Eliminando imagen..." : "Removing image...",
            () => ExecuteRemoveImageCoreAsync(drive, img.RelativePath));
    }

    private async Task ExecuteRemoveImageCoreAsync(UsbDriveInfo drive, string imagePath)
    {
        var res = await _cli.RemoveImageAsync(
            drive.DriveLetterOrMount,
            imagePath,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadSelectedImagesDriveAsync();
    }

    private async Task RunSaveOrderAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null)
        {
            return;
        }

        var ordered = _currentImages.Select(i => i.RelativePath).ToList();
        var mode = _cmbMenuMode.SelectedIndex == 1 ? "tree" : "list";
        var timeout = (int)_numTimeout.Value;

        await RunBusyAsync(
            _loc.T("images.progress.updating_json"),
            () => ExecuteSaveOrderCoreAsync(drive, ordered, mode, timeout));
    }

    private async Task ExecuteSaveOrderCoreAsync(UsbDriveInfo drive, List<string> ordered, string mode, int timeout)
    {
        var res = await _cli.SaveBootMenuOrderAsync(
            drive.DriveLetterOrMount,
            ordered,
            _selectedDefaultImagePath,
            timeout,
            mode,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            SetLastCommand);

        ShowOperationOutcome(res);
    }

    private async Task RunPreviewVentoyJsonAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null)
        {
            return;
        }

        var json = await _cli.GetVentoyJsonAsync(drive.DriveLetterOrMount, CurrentLocaleCode, SetLastCommand);
        using var preview = new ScriptPreviewForm(
            $"/ventoy/ventoy.json — {drive.DriveLetterOrMount}",
            IsEs ? "Configuración activa del menú Ventoy" : "Active Ventoy boot menu configuration",
            json,
            IsEs);
        await preview.ShowDialogAsync(this);
    }
}
