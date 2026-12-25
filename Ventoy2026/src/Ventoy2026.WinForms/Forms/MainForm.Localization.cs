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
        _tabImages.Text = IsEs ? "3. Imágenes y Menú" : "3. Images & Menu";
        _tabUnattended.Text = IsEs ? "4. Desatendida" : "4. Unattended";
        _tabCatalog.Text = IsEs ? "5. Catálogo & Idiomas" : "5. Catalog & Languages";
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
        _btnUnattendedCreate.Text = IsEs ? "Generar y vincular" : "Generate & bind";
        _btnUnattendedPreview.Text = IsEs ? "Vista previa script" : "Preview script";
        _btnUnattendedRemove.Text = IsEs ? "Eliminar asignación" : "Remove binding";

        _btnCatalogDownload.Text = IsEs ? "Descargar e insertar en menú" : "Download & insert into menu";
        _chkIncludeSupportIso.Text = IsEs ? "Incluir ISO bootable de Soporte (F8)" : "Include bootable Support ISO (F8)";
        _btnInstallRepairIso.Text = IsEs ? "Instalar ISO Reparación IT de serie" : "Install bundled IT Repair ISO";
        _btnImportTranslation.Text = IsEs ? "Importar .json / .crkwtranslation" : "Import .json / .crkwtranslation";

        _txtHelp.Text = _loc.T("help.body");
        UpdateInstallCommandPreview();
    }
}
