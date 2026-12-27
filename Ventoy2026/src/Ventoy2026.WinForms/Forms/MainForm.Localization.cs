namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private bool _suppressLanguageChange;

    private void WireLocalizationEvents()
    {
        _cmbLanguage.SelectedIndexChanged += OnLanguageChanged;
        _lstTranslations.DoubleClick += OnTranslationListDoubleClick;
    }

    private void PopulateLanguageSelectors()
    {
        _suppressLanguageChange = true;
        try { RefreshLanguageControls(); }
        finally { _suppressLanguageChange = false; }
    }

    private void RefreshLanguageControls()
    {
        _loc.ReloadExternalPacks();
        var packs = _loc.AvailablePacks;

        _cmbLanguage.Items.Clear();
        _lstTranslations.Items.Clear();

        var activeIndex = 0;
        for (var i = 0; i < packs.Count; i++)
        {
            var pack = packs[i];
            _cmbLanguage.Items.Add($"{pack.DisplayName} ({pack.LocaleCode})");
            _lstTranslations.Items.Add($"[{pack.Format}] {pack.LocaleCode} — {pack.DisplayName} (by {pack.Author})");

            if (pack.LocaleCode.Equals(_loc.CurrentLocaleCode, StringComparison.OrdinalIgnoreCase))
            {
                activeIndex = i;
            }
        }

        if (_cmbLanguage.Items.Count > 0)
        {
            _cmbLanguage.SelectedIndex = activeIndex;
        }
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        if (_suppressLanguageChange)
        {
            return;
        }

        var packs = _loc.AvailablePacks;
        if (_cmbLanguage.SelectedIndex < 0 || _cmbLanguage.SelectedIndex >= packs.Count)
        {
            return;
        }

        _loc.TrySetLanguage(packs[_cmbLanguage.SelectedIndex].LocaleCode);
        ApplyLocalization();
    }

    private void OnTranslationListDoubleClick(object? sender, EventArgs e)
    {
        var packs = _loc.AvailablePacks;
        if (_lstTranslations.SelectedIndex < 0 || _lstTranslations.SelectedIndex >= packs.Count)
        {
            return;
        }

        _loc.TrySetLanguage(packs[_lstTranslations.SelectedIndex].LocaleCode);
        PopulateLanguageSelectors();
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        _txtUnattendedPass.PlaceholderText = IsEs ? "Vacía: se genera una aleatoria" : "Empty: a random one is generated";
        Text = _loc.T("app.title");
        _lblTitle.Text = _loc.T("app.title");
        _lnkWebsite.Text = _loc.T("app.url");

        _btnGlobalRefresh.Text = IsEs ? "↻ Refrescar USB" : "↻ Refresh USB";
        _tabInstall.Text = $"1. {_loc.T("menu.main.install")}";
        _tabUpdate.Text = $"2. {_loc.T("menu.main.update")}";
        _tabImages.Text = IsEs ? "3. Imágenes y Menú" : "3. Images and Menu";
        _tabUnattended.Text = IsEs ? "4. Desatendida" : "4. Unattended";
        _tabCatalog.Text = IsEs ? "5. Catálogo e Idiomas" : "5. Catalog and Languages";
        _tabHelp.Text = $"6. {_loc.T("menu.main.help")} / CLI";

        _chkReserveSpace.Text = IsEs ? "Preservar espacio al final del disco" : "Preserve space at end of disk";
        _chkAlign4K.Text = IsEs ? "Alinear partición con 4KB (recomendado)" : "Align partition with 4KB (recommended)";
        _btnInstallRun.Text = IsEs ? "Instalar Ventoy" : "Install Ventoy";

        _btnUpdateSelected.Text = IsEs ? "Actualizar seleccionado" : "Update selected";
        _btnUpdateAll.Text = _loc.T("update.all");

        _btnAddImage.Text = IsEs ? "+ Añadir imagen" : "+ Add image";
        _btnMoveUp.Text = IsEs ? "↑ Subir" : "↑ Move up";
        _btnMoveDown.Text = IsEs ? "↓ Bajar" : "↓ Move down";
        _btnMoveTop.Text = IsEs ? "⬆ Mover al #1" : "⬆ Move to #1";
        _btnSetDefault.Text = IsEs ? "★ Por defecto" : "★ Set default";
        _btnEditAlias.Text = IsEs ? "Editar alias" : "Edit alias";
        _btnRemoveImage.Text = IsEs ? "Eliminar imagen" : "Remove image";
        _btnSaveOrder.Text = IsEs ? "Guardar ventoy.json" : "Save ventoy.json";
        _btnPreviewJson.Text = IsEs ? "Ver ventoy.json" : "View ventoy.json";

        _chkBypassWin11.Text = IsEs ? "Omitir TPM / Secure Boot / RAM" : "Bypass TPM / Secure Boot / RAM";
        _chkEnableSsh.Text = IsEs ? "Activar OpenSSH automáticamente" : "Enable OpenSSH automatically";
        _btnUnattendedCreate.Text = IsEs ? "Generar y vincular" : "Generate and bind";
        _btnUnattendedPreview.Text = IsEs ? "Vista previa script" : "Preview script";
        _btnUnattendedRemove.Text = IsEs ? "Eliminar asignación" : "Remove binding";

        _btnCatalogDownload.Text = IsEs ? "Descargar e insertar en menú" : "Download and insert into menu";
        _chkIncludeSupportIso.Text = IsEs ? "Incluir ISO bootable de Soporte (F8)" : "Include bootable Support ISO (F8)";
        _btnInstallRepairIso.Text = IsEs ? "Instalar ISO Reparación IT de serie" : "Install bundled IT Repair ISO";
        _btnImportTranslation.Text = IsEs ? "Importar .json / .crkwtranslation" : "Import .json / .crkwtranslation";

        TranslateFormRows();
        TranslateColumns();
        _txtHelp.Text = _loc.T("help.body");
        // Otherwise Windows selects the whole text when its tab opens.
        _txtHelp.Select(0, 0);
        UpdateInstallCommandPreview();
    }

    private void TranslateFormRows()
    {
        WriteRows(_cmbInstallDrive, IsEs
            ? ["1. Pendrive destino:", "2. Tipo de partición:", "3. Formato de disco:", "4. Tamaño de cluster:", "5. Preservar espacio:", "6. Alineación 4KB:"]
            : ["1. Target USB drive:", "2. Partition style:", "3. File system:", "4. Cluster size:", "5. Preserve space:", "6. 4KB alignment:"]);
        WriteRows(_cmbUnattendedDrive, IsEs
            ? ["Pendrive Ventoy:", "Imagen ISO:", "Sistema / Plantilla:", "Nombre del equipo:", "Usuario:", "Contraseña:", "Idioma y región:", "Teclado:", "Clave de Windows:"]
            : ["Ventoy USB drive:", "ISO image:", "System / Template:", "Computer name:", "User:", "Password:", "Language and region:", "Keyboard:", "Windows key:"]);

        var byDefault = IsEs ? "por defecto" : "default";
        WriteItems(_cmbPartition, $"MBR ({byDefault})");
        WriteItems(_cmbFileSystem, $"exFAT ({byDefault})");
        WriteItems(_cmbCluster, IsEs ? "Por defecto" : "Default");
        WriteItems(_cmbCatalogCategory, IsEs ? "Todas" : "All");
        WriteItems(_cmbCatalogPosition, IsEs ? ["Arriba (#1)", "Abajo"] : ["Top (#1)", "Bottom"]);
    }

    private void TranslateColumns()
    {
        WriteColumns(_lvUpdateDrives, IsEs
            ? ["Unidad", "Pendrive", "Capacidad", "Ventoy", "Partición"]
            : ["Drive", "USB drive", "Capacity", "Ventoy", "Partitions"]);
        WriteColumns(_lvImages, IsEs
            ? ["#", "Ruta en pendrive", "Alias", "Tamaño", "Def."]
            : ["#", "Path on the USB drive", "Alias", "Size", "Def."]);
        WriteColumns(_lvUnattended, IsEs
            ? ["Imagen ISO", "Plantilla", "Espera"]
            : ["ISO image", "Template", "Timeout"]);
    }

    /// <summary>Writes the labels at the left of the rows of a form.</summary>
    private static void WriteRows(Control first, string[] texts)
    {
        var grid = (TableLayoutPanel)first.Parent!;
        for (var row = 0; row < texts.Length; row++)
        {
            grid.GetControlFromPosition(0, row)!.Text = texts[row];
        }
    }

    /// <summary>Writes the first options of a list, and keeps the chosen one.</summary>
    private static void WriteItems(ComboBox list, params string[] texts)
    {
        for (var index = 0; index < texts.Length; index++)
        {
            if (!texts[index].Equals(list.Items[index] as string, StringComparison.Ordinal))
            {
                list.Items[index] = texts[index];
            }
        }
    }

    private static void WriteColumns(ListView list, string[] texts)
    {
        for (var column = 0; column < texts.Length; column++)
        {
            list.Columns[column].Text = texts[column];
        }
    }
}
