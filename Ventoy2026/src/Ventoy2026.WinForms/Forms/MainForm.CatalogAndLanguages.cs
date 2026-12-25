using Ventoy2026.Core.Models;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private List<OfficialIsoEntry> _catalogEntries = [];

    private void WireCatalogEvents()
    {
        _cmbCatalogCategory.SelectedIndexChanged += async (_, _) => await LoadCatalogItemsAsync();
        _btnCatalogDownload.Click += async (_, _) => await RunCatalogDownloadAsync();
        _btnInstallRepairIso.Click += async (_, _) => await RunInstallRepairIsoAsync();
        _btnImportTranslation.Click += async (_, _) => await RunImportTranslationAsync();
    }

    private void BindCatalogDrives()
    {
        var previousIndex = _cmbCatalogDrive.SelectedIndex;
        var installed = GetInstalledDrives();
        var tag = _loc.T("drive.installed_tag");

        _cmbCatalogDrive.Items.Clear();
        foreach (var drive in installed)
        {
            _cmbCatalogDrive.Items.Add(drive.GetDisplayLabel(tag));
        }

        if (_cmbCatalogDrive.Items.Count > 0)
        {
            _cmbCatalogDrive.SelectedIndex = Math.Clamp(previousIndex, 0, _cmbCatalogDrive.Items.Count - 1);
        }
    }

    private UsbDriveInfo? GetSelectedCatalogDrive()
    {
        var installed = GetInstalledDrives();
        return _cmbCatalogDrive.SelectedIndex >= 0 && _cmbCatalogDrive.SelectedIndex < installed.Count
            ? installed[_cmbCatalogDrive.SelectedIndex]
            : null;
    }

    private async Task LoadCatalogItemsAsync()
    {
        var category = _cmbCatalogCategory.SelectedIndex <= 0
            ? null
            : _cmbCatalogCategory.SelectedItem?.ToString();

        var items = await ReadOrWarnAsync(_cli.ListCatalogAsync(category, CurrentLocaleCode, SetLastCommand));
        _catalogEntries = [.. items];

        _clbCatalogIsos.Items.Clear();
        foreach (var entry in _catalogEntries)
        {
            _clbCatalogIsos.Items.Add($"[{entry.Category}] {entry.Name} ({entry.EstimatedSizeMb} MB)");
        }
    }

    private async Task RunCatalogDownloadAsync()
    {
        var drive = GetSelectedCatalogDrive();
        if (drive is null)
        {
            MessageBox.Show(this, _loc.T("drive.none_installed"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var selectedIds = new List<string>();
        foreach (int index in _clbCatalogIsos.CheckedIndices)
        {
            if (index >= 0 && index < _catalogEntries.Count)
            {
                selectedIds.Add(_catalogEntries[index].Id);
            }
        }

        if (selectedIds.Count == 0)
        {
            MessageBox.Show(
                this,
                IsEs ? "Marca al menos una imagen ISO oficial del catálogo." : "Check at least one official ISO image from the catalog.",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var position = _cmbCatalogPosition.SelectedIndex == 0 ? "top" : "bottom";
        await RunBusyAsync(
            IsEs ? "Descargando ISOs oficiales..." : "Downloading official ISOs...",
            () => ExecuteCatalogDownloadCoreAsync(drive, selectedIds, position));
    }

    private async Task ExecuteCatalogDownloadCoreAsync(
        UsbDriveInfo drive,
        List<string> orderedIds,
        string position)
    {
        var res = await _cli.DownloadCatalogAsync(
            drive.DriveLetterOrMount,
            orderedIds,
            position,
            folder: "ISO",
            _chkDryRun.Checked,
            CurrentLocaleCode,
            CreateUiProgress(),
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadSelectedImagesDriveAsync();
    }

    private async Task RunInstallRepairIsoAsync()
    {
        var drive = GetSelectedCatalogDrive();
        if (drive is null)
        {
            MessageBox.Show(this, _loc.T("drive.none_installed"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        await RunBusyAsync(
            IsEs ? "Instalando ISO de reparación IT..." : "Installing bundled IT Repair ISO...",
            () => ExecuteRepairInstallCoreAsync(drive, _chkIncludeSupportIso.Checked));
    }

    private async Task ExecuteRepairInstallCoreAsync(UsbDriveInfo drive, bool includeSupportIso)
    {
        var res = await _cli.InstallItRepairIsoAsync(
            drive.DriveLetterOrMount,
            includeSupportIso,
            _chkDryRun.Checked,
            CurrentLocaleCode,
            CreateUiProgress(),
            SetLastCommand);

        ShowOperationOutcome(res);
        await LoadSelectedImagesDriveAsync();
    }

    private async Task RunImportTranslationAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Title = IsEs ? "Importar paquete de traducción" : "Import translation pack",
            Filter = "CroketWorld Translations (*.crkwtranslation;*.json)|*.crkwtranslation;*.json|All files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await RunBusyAsync(
            IsEs ? "Importando traducción..." : "Importing translation pack...",
            () => ExecuteImportTranslationCoreAsync(dialog.FileName));
    }

    private async Task ExecuteImportTranslationCoreAsync(string filePath)
    {
        var res = await _cli.ImportTranslationAsync(filePath, SetLastCommand);
        PopulateLanguageSelectors();
        ApplyLocalization();
        ShowOperationOutcome(res);
    }
}
