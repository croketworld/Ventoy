using System.Diagnostics;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.WinForms.Services;
using Ventoy2026.WinForms.Theme;

namespace Ventoy2026.WinForms.Forms;

/// <summary>
/// Main WinForms desktop window for Ventoy 2026 by CroketWorld.
/// Every action delegates directly to ventoy2026.exe via VentoyCliClient,
/// providing a clean, friendly GUI while displaying live progress and CLI transparency.
/// </summary>
public sealed class MainForm : Form
{
    private readonly VentoyCliClient _cli;
    private readonly LocalizationService _loc;
    private List<UsbDriveInfo> _allDrives = [];
    private List<BootImageInfo> _currentImages = [];
    private bool _isBusy;

    // Header controls
    private readonly Label _lblTitle = new();
    private readonly LinkLabel _lnkWebsite = new();
    private readonly ComboBox _cmbLanguage = new();
    private readonly CheckBox _chkDryRun = new();
    private readonly Button _btnGlobalRefresh;

    // Navigation & main tab area
    private readonly TabControl _tabs = new();
    private readonly TabPage _tabInstall = new();
    private readonly TabPage _tabUpdate = new();
    private readonly TabPage _tabImages = new();
    private readonly TabPage _tabUnattended = new();
    private readonly TabPage _tabHelp = new();

    // Install tab controls
    private readonly ComboBox _cmbInstallDrive = new();
    private readonly ComboBox _cmbPartition = new();
    private readonly ComboBox _cmbFileSystem = new();
    private readonly ComboBox _cmbCluster = new();
    private readonly CheckBox _chkReserveSpace = new();
    private readonly TextBox _txtReserveSize = new();
    private readonly CheckBox _chkAlign4K = new();
    private readonly Label _lblInstallPreview = new();
    private readonly Button _btnInstallRun;

    // Update tab controls
    private readonly ListView _lvUpdateDrives = new();
    private readonly Button _btnUpdateSelected;
    private readonly Button _btnUpdateAll;

    // Phase 2 Images & Boot Order controls
    private readonly ComboBox _cmbImagesDrive = new();
    private readonly ListView _lvImages = new();
    private readonly Button _btnAddImage;
    private readonly Button _btnMoveUp;
    private readonly Button _btnMoveDown;
    private readonly Button _btnMoveTop;
    private readonly Button _btnSetDefault;
    private readonly Button _btnEditAlias;
    private readonly Button _btnRemoveImage;
    private readonly ComboBox _cmbMenuMode = new();
    private readonly NumericUpDown _numTimeout = new();
    private readonly Button _btnSaveOrder;
    private readonly Button _btnPreviewJson;
    private string? _selectedDefaultImagePath;

    // Phase 4 Unattended Installations controls
    private readonly ComboBox _cmbUnattendedDrive = new();
    private readonly ComboBox _cmbUnattendedIso = new();
    private readonly ComboBox _cmbUnattendedOs = new();
    private readonly TextBox _txtUnattendedHost = new();
    private readonly TextBox _txtUnattendedUser = new();
    private readonly TextBox _txtUnattendedPass = new();
    private readonly TextBox _txtUnattendedLocale = new();
    private readonly TextBox _txtUnattendedKb = new();
    private readonly TextBox _txtUnattendedKey = new();
    private readonly CheckBox _chkBypassWin11 = new();
    private readonly CheckBox _chkEnableSsh = new();
    private readonly Button _btnUnattendedCreate;
    private readonly Button _btnUnattendedPreview;
    private readonly Button _btnUnattendedRemove;
    private readonly ListView _lvUnattended = new();
    private List<BootImageInfo> _unattendedDriveImages = [];
    private List<UnattendedAssignment> _currentAssignments = [];

    // Help tab
    private readonly TextBox _txtHelp = new();

    // Bottom progress & CLI command bar
    private readonly ColoredProgressBar _progressBar = new();
    private readonly Label _lblStage = new();
    private readonly Label _lblLastCli = new();

    public MainForm(VentoyCliClient cli, LocalizationService localization)
    {
        _cli = cli;
        _loc = localization;

        Text = "Ventoy 2026 by CroketWorld";
        MinimumSize = new Size(940, 650);
        Size = new Size(1040, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = VentoyTheme.BgCanvas;
        ForeColor = VentoyTheme.TextPrimary;
        Font = VentoyTheme.BodyFont;

        TryLoadWindowIcon();

        _btnGlobalRefresh = VentoyTheme.CreateSecondaryButton("Refrescar USB");
        _btnInstallRun = VentoyTheme.CreatePrimaryButton("Instalar Ventoy");
        _btnUpdateSelected = VentoyTheme.CreatePrimaryButton("Actualizar seleccionado");
        _btnUpdateAll = VentoyTheme.CreateSecondaryButton("Actualizar todos");
        _btnAddImage = VentoyTheme.CreatePrimaryButton("+ Añadir imagen");
        _btnMoveUp = VentoyTheme.CreateSecondaryButton("↑ Subir");
        _btnMoveDown = VentoyTheme.CreateSecondaryButton("↓ Bajar");
        _btnMoveTop = VentoyTheme.CreateSecondaryButton("⬆ #1");
        _btnSetDefault = VentoyTheme.CreateSecondaryButton("★ Por defecto");
        _btnEditAlias = VentoyTheme.CreateSecondaryButton("Alias");
        _btnRemoveImage = VentoyTheme.CreateDangerButton("Eliminar");
        _btnSaveOrder = VentoyTheme.CreatePrimaryButton("Guardar orden en ventoy.json");
        _btnPreviewJson = VentoyTheme.CreateSecondaryButton("Ver ventoy.json");
        _btnUnattendedCreate = VentoyTheme.CreatePrimaryButton("Generar y vincular");
        _btnUnattendedPreview = VentoyTheme.CreateSecondaryButton("Vista previa script");
        _btnUnattendedRemove = VentoyTheme.CreateDangerButton("Eliminar asignación");

        BuildLayout();
        ApplyLocalization();
        WireEvents();

        Shown += async (_, _) => await RefreshDrivesAsync();
    }

    private string CurrentLangCode => _loc.CurrentLanguage == AppLanguage.Spanish ? "es" : "en";
    private bool IsEs => _loc.CurrentLanguage == AppLanguage.Spanish;

    private void TryLoadWindowIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.ico");
            if (File.Exists(iconPath))
            {
                Icon = new Icon(iconPath);
            }
        }
        catch
        {
            // Keep default application icon if asset is unavailable
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            BackColor = VentoyTheme.BgCanvas
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));

        root.Controls.Add(BuildHeaderPanel(), 0, 0);
        root.Controls.Add(BuildTabsControl(), 0, 1);
        root.Controls.Add(BuildFooterPanel(), 0, 2);

        Controls.Add(root);
    }

    private Control BuildHeaderPanel()
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = VentoyTheme.BgSurface,
            Padding = new Padding(16, 10, 16, 10)
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var logoBox = new PictureBox
        {
            Size = new Size(38, 38),
            SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 2, 12, 0)
        };
        var pngPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.png");
        if (File.Exists(pngPath))
        {
            logoBox.ImageLocation = pngPath;
        }

        var brandStack = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        _lblTitle.AutoSize = true;
        _lblTitle.Font = VentoyTheme.TitleFont;
        _lblTitle.ForeColor = Color.White;
        _lblTitle.Text = "Ventoy 2026 by CroketWorld";

        _lnkWebsite.AutoSize = true;
        _lnkWebsite.Text = "https://croket.tech";
        _lnkWebsite.LinkColor = VentoyTheme.AccentCyan;
        _lnkWebsite.ActiveLinkColor = Color.White;
        _lnkWebsite.LinkBehavior = LinkBehavior.HoverUnderline;
        _lnkWebsite.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://croket.tech") { UseShellExecute = true });
            }
            catch
            {
                // Ignore browser launch issues
            }
        };

        brandStack.Controls.Add(_lblTitle);
        brandStack.Controls.Add(_lnkWebsite);
        leftFlow.Controls.Add(logoBox);
        leftFlow.Controls.Add(brandStack);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = Color.Transparent
        };

        _chkDryRun.AutoSize = true;
        _chkDryRun.ForeColor = VentoyTheme.TextMuted;
        _chkDryRun.Margin = new Padding(0, 8, 12, 0);
        _chkDryRun.Text = "Dry-Run";

        _cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbLanguage.Width = 110;
        _cmbLanguage.BackColor = VentoyTheme.BgInput;
        _cmbLanguage.ForeColor = VentoyTheme.TextPrimary;
        _cmbLanguage.Items.AddRange(["Español", "English"]);
        _cmbLanguage.SelectedIndex = _loc.CurrentLanguage == AppLanguage.Spanish ? 0 : 1;
        _cmbLanguage.Margin = new Padding(0, 4, 10, 0);

        _btnGlobalRefresh.Margin = new Padding(0, 1, 0, 0);

        rightFlow.Controls.Add(_chkDryRun);
        rightFlow.Controls.Add(_cmbLanguage);
        rightFlow.Controls.Add(_btnGlobalRefresh);

        header.Controls.Add(rightFlow);
        header.Controls.Add(leftFlow);
        return header;
    }

    private Control BuildTabsControl()
    {
        _tabs.Dock = DockStyle.Fill;
        _tabs.Padding = new Point(16, 8);

        foreach (var page in new[] { _tabInstall, _tabUpdate, _tabImages, _tabUnattended, _tabHelp })
        {
            page.BackColor = VentoyTheme.BgCanvas;
            page.ForeColor = VentoyTheme.TextPrimary;
            page.Padding = new Padding(18);
        }

        BuildInstallTab();
        BuildUpdateTab();
        BuildImagesTab();
        BuildUnattendedTab();
        BuildHelpTab();

        _tabs.TabPages.AddRange([_tabInstall, _tabUpdate, _tabImages, _tabUnattended, _tabHelp]);
        return _tabs;
    }

    private void BuildInstallTab()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 8,
            Padding = new Padding(4)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        StyleCombo(_cmbInstallDrive, 460);
        StyleCombo(_cmbPartition, 220);
        _cmbPartition.Items.AddRange(["MBR", "GPT"]);
        _cmbPartition.SelectedIndex = 0;

        StyleCombo(_cmbFileSystem, 220);
        _cmbFileSystem.Items.AddRange(["exFAT", "NTFS", "FAT32", "UDF"]);
        _cmbFileSystem.SelectedIndex = 0;

        StyleCombo(_cmbCluster, 220);
        foreach (var c in ClusterSizeOption.All)
        {
            _cmbCluster.Items.Add(c.IsDefault ? "default" : c.DisplayLabel);
        }
        _cmbCluster.SelectedIndex = 0;

        var reserveFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        _chkReserveSpace.AutoSize = true;
        _chkReserveSpace.Margin = new Padding(0, 6, 12, 0);
        _txtReserveSize.Width = 140;
        _txtReserveSize.BackColor = VentoyTheme.BgInput;
        _txtReserveSize.ForeColor = VentoyTheme.TextPrimary;
        _txtReserveSize.PlaceholderText = "1gb / 512mb";
        _txtReserveSize.Enabled = false;
        reserveFlow.Controls.Add(_chkReserveSpace);
        reserveFlow.Controls.Add(_txtReserveSize);

        _chkAlign4K.AutoSize = true;
        _chkAlign4K.Checked = true;

        _lblInstallPreview.AutoSize = true;
        _lblInstallPreview.Font = VentoyTheme.MonoFont;
        _lblInstallPreview.ForeColor = VentoyTheme.AccentCyan;
        _lblInstallPreview.Margin = new Padding(0, 8, 0, 8);

        AddFormRow(grid, 0, "Pendrive USB", _cmbInstallDrive);
        AddFormRow(grid, 1, "Tipo de partición", _cmbPartition);
        AddFormRow(grid, 2, "Formato de disco", _cmbFileSystem);
        AddFormRow(grid, 3, "Tamaño de cluster", _cmbCluster);
        AddFormRow(grid, 4, "Espacio reservado", reserveFlow);
        AddFormRow(grid, 5, "Alineación 4KB", _chkAlign4K);
        AddFormRow(grid, 6, "CLI", _lblInstallPreview);
        AddFormRow(grid, 7, "", _btnInstallRun);

        _tabInstall.Controls.Add(grid);
    }

    private void BuildUpdateTab()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        _lvUpdateDrives.Dock = DockStyle.Fill;
        _lvUpdateDrives.View = View.Details;
        _lvUpdateDrives.FullRowSelect = true;
        _lvUpdateDrives.GridLines = false;
        _lvUpdateDrives.BackColor = VentoyTheme.BgSurface;
        _lvUpdateDrives.ForeColor = VentoyTheme.TextPrimary;
        _lvUpdateDrives.Columns.Add("Unidad", 110);
        _lvUpdateDrives.Columns.Add("Dispositivo", 320);
        _lvUpdateDrives.Columns.Add("Capacidad", 110);
        _lvUpdateDrives.Columns.Add("Ventoy", 140);

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 10, 0, 0)
        };
        btnBar.Controls.Add(_btnUpdateSelected);
        btnBar.Controls.Add(_btnUpdateAll);

        layout.Controls.Add(_lvUpdateDrives, 0, 0);
        layout.Controls.Add(btnBar, 0, 1);
        _tabUpdate.Controls.Add(layout);
    }

    private void BuildImagesTab()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        // Top drive & add toolbar
        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        StyleCombo(_cmbImagesDrive, 380);
        _cmbImagesDrive.Margin = new Padding(0, 4, 12, 0);
        topBar.Controls.Add(_cmbImagesDrive);
        topBar.Controls.Add(_btnAddImage);
        topBar.Controls.Add(_btnPreviewJson);

        // Middle: image order list + right side reorder buttons
        var middle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));

        _lvImages.Dock = DockStyle.Fill;
        _lvImages.View = View.Details;
        _lvImages.FullRowSelect = true;
        _lvImages.BackColor = VentoyTheme.BgSurface;
        _lvImages.ForeColor = VentoyTheme.TextPrimary;
        _lvImages.Columns.Add("#", 44);
        _lvImages.Columns.Add("Ruta en pendrive", 250);
        _lvImages.Columns.Add("Alias en menú", 190);
        _lvImages.Columns.Add("Tamaño", 95);
        _lvImages.Columns.Add("Estado", 110);

        var sideActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(10, 0, 0, 0)
        };
        foreach (var b in new[] { _btnMoveUp, _btnMoveDown, _btnMoveTop, _btnSetDefault, _btnEditAlias, _btnRemoveImage })
        {
            b.Width = 128;
            b.AutoSize = false;
            b.Margin = new Padding(0, 0, 0, 8);
            sideActions.Controls.Add(b);
        }

        middle.Controls.Add(_lvImages, 0, 0);
        middle.Controls.Add(sideActions, 1, 0);

        // Bottom boot menu settings bar
        var bottomBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };

        StyleCombo(_cmbMenuMode, 140);
        _cmbMenuMode.Items.AddRange(["ListView", "TreeView"]);
        _cmbMenuMode.SelectedIndex = 0;
        _cmbMenuMode.Margin = new Padding(0, 4, 14, 0);

        var lblTimeout = new Label
        {
            Text = "Timeout (s):",
            AutoSize = true,
            ForeColor = VentoyTheme.TextMuted,
            Margin = new Padding(0, 8, 6, 0)
        };
        _numTimeout.Width = 72;
        _numTimeout.Minimum = 0;
        _numTimeout.Maximum = 300;
        _numTimeout.BackColor = VentoyTheme.BgInput;
        _numTimeout.ForeColor = VentoyTheme.TextPrimary;
        _numTimeout.Margin = new Padding(0, 4, 16, 0);

        bottomBar.Controls.Add(_cmbMenuMode);
        bottomBar.Controls.Add(lblTimeout);
        bottomBar.Controls.Add(_numTimeout);
        bottomBar.Controls.Add(_btnSaveOrder);

        layout.Controls.Add(topBar, 0, 0);
        layout.Controls.Add(middle, 0, 1);
        layout.Controls.Add(bottomBar, 0, 2);
        _tabImages.Controls.Add(layout);
    }

    private void BuildUnattendedTab()
    {
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        var formGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 11,
            AutoScroll = true,
            Padding = new Padding(0, 0, 12, 0)
        };
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        StyleCombo(_cmbUnattendedDrive, 300);
        StyleCombo(_cmbUnattendedIso, 300);
        StyleCombo(_cmbUnattendedOs, 300);
        _cmbUnattendedOs.Items.AddRange([
            "Windows 11 (autounattend.xml)",
            "Windows 10 (autounattend.xml)",
            "Ubuntu Autoinstall (user-data)",
            "Debian Preseed (preseed.cfg)",
            "Fedora / RHEL Kickstart (ks.cfg)"
        ]);
        _cmbUnattendedOs.SelectedIndex = 0;

        StyleTextBox(_txtUnattendedHost, "CROKET-PC");
        StyleTextBox(_txtUnattendedUser, "croket");
        StyleTextBox(_txtUnattendedPass, "ChangeMe2026!");
        StyleTextBox(_txtUnattendedLocale, "es-ES");
        StyleTextBox(_txtUnattendedKb, "es");
        StyleTextBox(_txtUnattendedKey, string.Empty);
        _txtUnattendedKey.PlaceholderText = "XXXXX-XXXXX-XXXXX-XXXXX-XXXXX";

        var optsFlow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown };
        _chkBypassWin11.AutoSize = true;
        _chkBypassWin11.Checked = true;
        _chkEnableSsh.AutoSize = true;
        _chkEnableSsh.Checked = true;
        optsFlow.Controls.Add(_chkBypassWin11);
        optsFlow.Controls.Add(_chkEnableSsh);

        var actionFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        actionFlow.Controls.Add(_btnUnattendedCreate);
        actionFlow.Controls.Add(_btnUnattendedPreview);

        AddFormRow(formGrid, 0, "Pendrive Ventoy", _cmbUnattendedDrive);
        AddFormRow(formGrid, 1, "Imagen ISO", _cmbUnattendedIso);
        AddFormRow(formGrid, 2, "Plantilla OS", _cmbUnattendedOs);
        AddFormRow(formGrid, 3, "Hostname", _txtUnattendedHost);
        AddFormRow(formGrid, 4, "Usuario", _txtUnattendedUser);
        AddFormRow(formGrid, 5, "Contraseña", _txtUnattendedPass);
        AddFormRow(formGrid, 6, "Locale", _txtUnattendedLocale);
        AddFormRow(formGrid, 7, "Teclado", _txtUnattendedKb);
        AddFormRow(formGrid, 8, "Product Key", _txtUnattendedKey);
        AddFormRow(formGrid, 9, "Opciones", optsFlow);
        AddFormRow(formGrid, 10, "", actionFlow);

        var rightPane = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(8, 0, 0, 0)
        };
        rightPane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightPane.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        _lvUnattended.Dock = DockStyle.Fill;
        _lvUnattended.View = View.Details;
        _lvUnattended.FullRowSelect = true;
        _lvUnattended.BackColor = VentoyTheme.BgSurface;
        _lvUnattended.ForeColor = VentoyTheme.TextPrimary;
        _lvUnattended.Columns.Add("ISO", 170);
        _lvUnattended.Columns.Add("Script /ventoy/scripts/", 200);

        var rightBtns = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        rightBtns.Controls.Add(_btnUnattendedRemove);

        rightPane.Controls.Add(_lvUnattended, 0, 0);
        rightPane.Controls.Add(rightBtns, 0, 1);

        split.Controls.Add(formGrid, 0, 0);
        split.Controls.Add(rightPane, 1, 0);
        _tabUnattended.Controls.Add(split);
    }

    private void BuildHelpTab()
    {
        _txtHelp.Dock = DockStyle.Fill;
        _txtHelp.Multiline = true;
        _txtHelp.ReadOnly = true;
        _txtHelp.ScrollBars = ScrollBars.Vertical;
        _txtHelp.BackColor = VentoyTheme.BgSurface;
        _txtHelp.ForeColor = VentoyTheme.TextPrimary;
        _txtHelp.Font = VentoyTheme.MonoFont;
        _txtHelp.BorderStyle = BorderStyle.FixedSingle;
        _tabHelp.Controls.Add(_txtHelp);
    }

    private Control BuildFooterPanel()
    {
        var footer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = VentoyTheme.BgSurface,
            Padding = new Padding(16, 8, 16, 8)
        };

        _progressBar.Dock = DockStyle.Top;

        var infoRow = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        _lblStage.Dock = DockStyle.Left;
        _lblStage.AutoSize = true;
        _lblStage.ForeColor = VentoyTheme.TextPrimary;

        _lblLastCli.Dock = DockStyle.Right;
        _lblLastCli.AutoSize = true;
        _lblLastCli.Font = VentoyTheme.MonoFont;
        _lblLastCli.ForeColor = VentoyTheme.TextMuted;

        infoRow.Controls.Add(_lblStage);
        infoRow.Controls.Add(_lblLastCli);

        footer.Controls.Add(infoRow);
        footer.Controls.Add(_progressBar);
        return footer;
    }

    private void WireEvents()
    {
        _cmbLanguage.SelectedIndexChanged += (_, _) =>
        {
            _loc.SetLanguage(_cmbLanguage.SelectedIndex == 0 ? AppLanguage.Spanish : AppLanguage.English);
            ApplyLocalization();
        };

        _btnGlobalRefresh.Click += async (_, _) => await RefreshDrivesAsync();

        _chkReserveSpace.CheckedChanged += (_, _) =>
        {
            _txtReserveSize.Enabled = _chkReserveSpace.Checked;
            UpdateInstallPreview();
        };

        _cmbInstallDrive.SelectedIndexChanged += (_, _) => UpdateInstallPreview();
        _cmbPartition.SelectedIndexChanged += (_, _) => UpdateInstallPreview();
        _cmbFileSystem.SelectedIndexChanged += (_, _) => UpdateInstallPreview();
        _cmbCluster.SelectedIndexChanged += (_, _) => UpdateInstallPreview();
        _txtReserveSize.TextChanged += (_, _) => UpdateInstallPreview();
        _chkAlign4K.CheckedChanged += (_, _) => UpdateInstallPreview();
        _chkDryRun.CheckedChanged += (_, _) => UpdateInstallPreview();

        _btnInstallRun.Click += async (_, _) => await RunInstallAsync();
        _btnUpdateSelected.Click += async (_, _) => await RunUpdateSelectedAsync();
        _btnUpdateAll.Click += async (_, _) => await RunUpdateAllAsync();

        _cmbImagesDrive.SelectedIndexChanged += async (_, _) => await LoadSelectedDriveImagesAsync();
        _btnAddImage.Click += async (_, _) => await RunAddImageAsync();
        _btnMoveUp.Click += (_, _) => MoveSelectedImage(-1);
        _btnMoveDown.Click += (_, _) => MoveSelectedImage(1);
        _btnMoveTop.Click += (_, _) => MoveSelectedImageToTop();
        _btnSetDefault.Click += (_, _) => MarkSelectedImageDefault();
        _btnEditAlias.Click += async (_, _) => await EditSelectedImageAliasAsync();
        _btnRemoveImage.Click += async (_, _) => await RemoveSelectedImageAsync();
        _btnSaveOrder.Click += async (_, _) => await SaveBootMenuOrderAsync();
        _btnPreviewJson.Click += async (_, _) => await ShowVentoyJsonModalAsync();

        _cmbUnattendedDrive.SelectedIndexChanged += async (_, _) => await LoadUnattendedDriveStateAsync();
        _btnUnattendedCreate.Click += async (_, _) => await RunCreateUnattendedAsync();
        _btnUnattendedPreview.Click += (_, _) => ShowUnattendedScriptPreview();
        _btnUnattendedRemove.Click += async (_, _) => await RunRemoveUnattendedAsync();
    }

    private void ApplyLocalization()
    {
        _tabInstall.Text = IsEs ? "1. Instalar" : "1. Install";
        _tabUpdate.Text = IsEs ? "2. Actualizar" : "2. Update";
        _tabImages.Text = IsEs ? "3. Imágenes y Menú" : "3. Images & Boot Order";
        _tabUnattended.Text = IsEs ? "4. Desatendida" : "4. Unattended";
        _tabHelp.Text = IsEs ? "5. Ayuda / CLI" : "5. Help / CLI";

        _btnGlobalRefresh.Text = IsEs ? "Refrescar USB" : "Refresh USB";
        _chkReserveSpace.Text = IsEs ? "Preservar espacio al final del disco" : "Preserve space at end of disk";
        _chkAlign4K.Text = IsEs ? "Alinear partición con 4KB (recomendado)" : "Align partition with 4KB (recommended)";
        _btnInstallRun.Text = IsEs ? "Instalar Ventoy" : "Install Ventoy";
        _btnUpdateSelected.Text = IsEs ? "Actualizar seleccionado" : "Update selected";
        _btnUpdateAll.Text = IsEs ? "Actualizar todos" : "Update all";

        _btnAddImage.Text = IsEs ? "+ Añadir imagen" : "+ Add image";
        _btnMoveUp.Text = IsEs ? "↑ Subir" : "↑ Move up";
        _btnMoveDown.Text = IsEs ? "↓ Bajar" : "↓ Move down";
        _btnMoveTop.Text = IsEs ? "⬆ Mover #1" : "⬆ Move #1";
        _btnSetDefault.Text = IsEs ? "★ Por defecto" : "★ Set default";
        _btnEditAlias.Text = IsEs ? "Editar alias" : "Edit alias";
        _btnRemoveImage.Text = IsEs ? "Eliminar" : "Remove";
        _btnSaveOrder.Text = IsEs ? "Guardar orden en /ventoy/ventoy.json" : "Save order to /ventoy/ventoy.json";
        _btnPreviewJson.Text = IsEs ? "Ver ventoy.json" : "View ventoy.json";

        _chkBypassWin11.Text = IsEs ? "Omitir TPM / SecureBoot / RAM (Win 11)" : "Bypass TPM / SecureBoot / RAM (Win 11)";
        _chkEnableSsh.Text = IsEs ? "Activar OpenSSH (Linux)" : "Enable OpenSSH server (Linux)";
        _btnUnattendedCreate.Text = IsEs ? "Generar y vincular" : "Generate & attach";
        _btnUnattendedPreview.Text = IsEs ? "Vista previa script" : "Preview script";
        _btnUnattendedRemove.Text = IsEs ? "Eliminar asignación" : "Remove assignment";

        _txtHelp.Text = _loc.T("help.body");
        _lblStage.Text = IsEs ? "Listo. Todas las acciones invocan ventoy2026.exe por CLI." : "Ready. All actions invoke ventoy2026.exe via CLI.";
        UpdateInstallPreview();
    }

    private async Task RefreshDrivesAsync()
    {
        SetBusy(true, IsEs ? "Escaneando pendrives vía ventoy2026 list --json..." : "Scanning USB drives via ventoy2026 list --json...");
        try
        {
            _allDrives = (await _cli.ListDrivesAsync(installedOnly: false, CurrentLangCode, SetLastCommand)).ToList();
            BindDriveLists();
            _lblStage.Text = IsEs
                ? $"Detectados {_allDrives.Count} pendrives USB."
                : $"Detected {_allDrives.Count} USB flash drives.";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void BindDriveLists()
    {
        var tag = _loc.T("drive.installed_tag");
        _cmbInstallDrive.Items.Clear();
        _cmbImagesDrive.Items.Clear();
        _cmbUnattendedDrive.Items.Clear();
        _lvUpdateDrives.Items.Clear();

        var installed = _allDrives.Where(d => d.IsVentoyInstalled).ToList();

        foreach (var d in _allDrives)
        {
            _cmbInstallDrive.Items.Add(d.GetDisplayLabel(tag));
        }
        if (_cmbInstallDrive.Items.Count > 0) _cmbInstallDrive.SelectedIndex = 0;

        foreach (var d in installed)
        {
            _cmbImagesDrive.Items.Add(d.GetDisplayLabel(tag));
            _cmbUnattendedDrive.Items.Add(d.GetDisplayLabel(tag));
            var row = new ListViewItem(d.DriveLetterOrMount) { Tag = d };
            row.SubItems.Add(d.Name);
            row.SubItems.Add(d.FormattedSize);
            row.SubItems.Add(d.InstalledVentoyVersion ?? "Ventoy");
            _lvUpdateDrives.Items.Add(row);
        }

        // "Actualizar todos" ONLY appears when there is more than one Ventoy pendrive
        _btnUpdateAll.Visible = installed.Count > 1;
        _btnUpdateAll.Text = IsEs ? $"Actualizar todos ({installed.Count})" : $"Update all ({installed.Count})";

        if (_cmbImagesDrive.Items.Count > 0)
        {
            _cmbImagesDrive.SelectedIndex = 0;
        }
        else
        {
            _currentImages.Clear();
            RenderImagesListView();
        }

        if (_cmbUnattendedDrive.Items.Count > 0)
        {
            _cmbUnattendedDrive.SelectedIndex = 0;
        }
        else
        {
            _cmbUnattendedIso.Items.Clear();
            _lvUnattended.Items.Clear();
        }

        UpdateInstallPreview();
    }

    private void UpdateInstallPreview()
    {
        var drive = GetSelectedInstallDrive();
        var letter = drive?.DriveLetterOrMount ?? "E:";
        var clusterOpt = ClusterSizeOption.All[Math.Max(0, _cmbCluster.SelectedIndex)];
        var args = new List<string>
        {
            "install",
            "--drive", letter,
            "--partition", (_cmbPartition.SelectedItem?.ToString() ?? "MBR").ToLowerInvariant(),
            "--fs", (_cmbFileSystem.SelectedItem?.ToString() ?? "exFAT").ToLowerInvariant(),
            "--cluster", clusterOpt.CliToken,
            "--align4k", _chkAlign4K.Checked ? "true" : "false",
            "--yes",
            "--json-progress"
        };
        if (_chkReserveSpace.Checked && !string.IsNullOrWhiteSpace(_txtReserveSize.Text))
        {
            args.Add("--reserve");
            args.Add(_txtReserveSize.Text.Trim());
        }
        if (_chkDryRun.Checked) args.Add("--dry-run");

        _lblInstallPreview.Text = _cli.FormatCommandPreview(args);
    }

    private async Task RunInstallAsync()
    {
        var drive = GetSelectedInstallDrive();
        if (drive is null)
        {
            MessageBox.Show(_loc.T("drive.none_found"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_chkReserveSpace.Checked && !SpaceSizeParser.TryParseToMegabytes(_txtReserveSize.Text, out _))
        {
            MessageBox.Show(_loc.T("install.reserve.invalid"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Double confirmation matching Ventoy 2026 safety rule
        var c1 = MessageBox.Show(
            _loc.T("install.confirm1", drive.DriveLetterOrMount),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (c1 != DialogResult.Yes) return;

        var c2 = MessageBox.Show(
            _loc.T("install.confirm2", drive.DriveLetterOrMount),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Exclamation,
            MessageBoxDefaultButton.Button2);
        if (c2 != DialogResult.Yes) return;

        var clusterOpt = ClusterSizeOption.All[Math.Max(0, _cmbCluster.SelectedIndex)];
        SetBusy(true, _loc.T("install.running", drive.DriveLetterOrMount));
        try
        {
            var res = await _cli.InstallAsync(
                drive.DriveLetterOrMount,
                _cmbPartition.SelectedItem?.ToString() ?? "MBR",
                _cmbFileSystem.SelectedItem?.ToString() ?? "exFAT",
                clusterOpt.CliToken,
                _chkReserveSpace.Checked ? _txtReserveSize.Text.Trim() : null,
                _chkAlign4K.Checked,
                _chkDryRun.Checked,
                CurrentLangCode,
                CreateUiProgress(),
                SetLastCommand);

            ShowOperationOutcome(res);
            await RefreshDrivesAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RunUpdateSelectedAsync()
    {
        if (_lvUpdateDrives.SelectedItems.Count == 0 || _lvUpdateDrives.SelectedItems[0].Tag is not UsbDriveInfo drive)
        {
            MessageBox.Show(_loc.T("update.select_hint"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SetBusy(true, _loc.T("update.running", drive.DriveLetterOrMount));
        try
        {
            var res = await _cli.UpdateAsync(
                drive.DriveLetterOrMount,
                updateAll: false,
                _chkDryRun.Checked,
                CurrentLangCode,
                CreateUiProgress(),
                SetLastCommand);

            ShowOperationOutcome(res);
            await RefreshDrivesAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RunUpdateAllAsync()
    {
        SetBusy(true, IsEs ? "Actualizando todos los pendrives con Ventoy..." : "Updating all Ventoy USB drives...");
        try
        {
            var res = await _cli.UpdateAsync(
                driveLetter: null,
                updateAll: true,
                _chkDryRun.Checked,
                CurrentLangCode,
                CreateUiProgress(),
                SetLastCommand);

            ShowOperationOutcome(res);
            await RefreshDrivesAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadSelectedDriveImagesAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null) return;

        _currentImages = (await _cli.ListImagesAsync(drive.DriveLetterOrMount, CurrentLangCode, SetLastCommand)).ToList();
        _selectedDefaultImagePath = _currentImages.FirstOrDefault(i => i.IsDefault)?.RelativePath;
        RenderImagesListView();
    }

    private void RenderImagesListView()
    {
        _lvImages.Items.Clear();
        var defTag = _loc.T("images.list.default_tag");

        for (int i = 0; i < _currentImages.Count; i++)
        {
            var img = _currentImages[i];
            var isDef = string.Equals(_selectedDefaultImagePath, img.RelativePath, StringComparison.OrdinalIgnoreCase);
            var item = new ListViewItem($"#{i + 1}") { Tag = img };
            item.SubItems.Add(img.RelativePath);
            item.SubItems.Add(img.Alias ?? string.Empty);
            item.SubItems.Add(img.FormattedSize);
            item.SubItems.Add(isDef ? $"★ {defTag}" : string.Empty);
            _lvImages.Items.Add(item);
        }
    }

    private async Task RunAddImageAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null) return;

        using var dialog = new OpenFileDialog
        {
            Title = IsEs ? "Seleccionar imagen arrancable para Ventoy" : "Select bootable image for Ventoy",
            Filter = "Ventoy Images (*.iso;*.wim;*.img;*.vhd;*.vhdx;*.efi)|*.iso;*.wim;*.img;*.vhd;*.vhdx;*.efi"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var alias = PromptTextDialog(
            IsEs ? "Alias en el menú (opcional)" : "Boot menu alias (optional)",
            IsEs ? "Nombre amigable para mostrar en el menú de Ventoy (deja vacío para usar el nombre del archivo):" : "Friendly display name in Ventoy menu (leave empty to use filename):",
            Path.GetFileNameWithoutExtension(dialog.FileName));

        SetBusy(true, _loc.T("images.add.running", drive.DriveLetterOrMount));
        try
        {
            var res = await _cli.AddImageAsync(
                drive.DriveLetterOrMount,
                dialog.FileName,
                targetSubFolder: "ISO",
                alias: string.IsNullOrWhiteSpace(alias) ? null : alias,
                _chkDryRun.Checked,
                CurrentLangCode,
                CreateUiProgress(),
                SetLastCommand);

            ShowOperationOutcome(res);
            await LoadSelectedDriveImagesAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void MoveSelectedImage(int delta)
    {
        if (_lvImages.SelectedIndices.Count == 0) return;
        var idx = _lvImages.SelectedIndices[0];
        var next = idx + delta;
        if (next < 0 || next >= _currentImages.Count) return;

        (_currentImages[idx], _currentImages[next]) = (_currentImages[next], _currentImages[idx]);
        RenderImagesListView();
        _lvImages.Items[next].Selected = true;
    }

    private void MoveSelectedImageToTop()
    {
        if (_lvImages.SelectedIndices.Count == 0) return;
        var idx = _lvImages.SelectedIndices[0];
        if (idx <= 0 || idx >= _currentImages.Count) return;

        var item = _currentImages[idx];
        _currentImages.RemoveAt(idx);
        _currentImages.Insert(0, item);
        RenderImagesListView();
        _lvImages.Items[0].Selected = true;
    }

    private void MarkSelectedImageDefault()
    {
        if (_lvImages.SelectedIndices.Count == 0) return;
        var idx = _lvImages.SelectedIndices[0];
        _selectedDefaultImagePath = _currentImages[idx].RelativePath;
        RenderImagesListView();
        _lvImages.Items[idx].Selected = true;
    }

    private async Task EditSelectedImageAliasAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null || _lvImages.SelectedIndices.Count == 0) return;

        var idx = _lvImages.SelectedIndices[0];
        var img = _currentImages[idx];
        var newAlias = PromptTextDialog(
            IsEs ? "Editar alias" : "Edit alias",
            img.RelativePath,
            img.Alias ?? string.Empty);

        if (newAlias is null) return;

        SetBusy(true, IsEs ? "Actualizando alias..." : "Updating alias...");
        try
        {
            var res = await _cli.SetImageAliasAsync(
                drive.DriveLetterOrMount,
                img.RelativePath,
                newAlias,
                _chkDryRun.Checked,
                CurrentLangCode,
                SetLastCommand);

            ShowOperationOutcome(res);
            await LoadSelectedDriveImagesAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RemoveSelectedImageAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null || _lvImages.SelectedIndices.Count == 0) return;

        var img = _currentImages[_lvImages.SelectedIndices[0]];
        var confirm = MessageBox.Show(
            _loc.T("images.remove.confirm", img.RelativePath),
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (confirm != DialogResult.Yes) return;

        SetBusy(true, IsEs ? "Eliminando imagen..." : "Removing image...");
        try
        {
            var res = await _cli.RemoveImageAsync(
                drive.DriveLetterOrMount,
                img.RelativePath,
                _chkDryRun.Checked,
                CurrentLangCode,
                SetLastCommand);

            ShowOperationOutcome(res);
            await LoadSelectedDriveImagesAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task SaveBootMenuOrderAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null) return;

        SetBusy(true, IsEs ? "Guardando /ventoy/ventoy.json..." : "Saving /ventoy/ventoy.json...");
        try
        {
            var mode = _cmbMenuMode.SelectedIndex == 1 ? "tree" : "list";
            var res = await _cli.SaveBootMenuOrderAsync(
                drive.DriveLetterOrMount,
                _currentImages.Select(i => i.RelativePath).ToList(),
                _selectedDefaultImagePath,
                (int)_numTimeout.Value,
                mode,
                _chkDryRun.Checked,
                CurrentLangCode,
                SetLastCommand);

            ShowOperationOutcome(res);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ShowVentoyJsonModalAsync()
    {
        var drive = GetSelectedImagesDrive();
        if (drive is null) return;

        var json = await _cli.GetVentoyJsonAsync(drive.DriveLetterOrMount, CurrentLangCode, SetLastCommand);
        using var preview = new Form
        {
            Text = $"/ventoy/ventoy.json — {drive.DriveLetterOrMount}",
            Size = new Size(560, 440),
            StartPosition = FormStartPosition.CenterParent,
            BackColor = VentoyTheme.BgCanvas,
            ForeColor = VentoyTheme.TextPrimary
        };
        var box = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = VentoyTheme.BgSurface,
            ForeColor = VentoyTheme.AccentCyan,
            Font = VentoyTheme.MonoFont,
            Text = json
        };
        preview.Controls.Add(box);
        preview.ShowDialog(this);
    }

    private async Task LoadUnattendedDriveStateAsync()
    {
        var drive = GetSelectedUnattendedDrive();
        if (drive is null) return;

        _unattendedDriveImages = (await _cli.ListImagesAsync(drive.DriveLetterOrMount, CurrentLangCode, SetLastCommand)).ToList();
        _cmbUnattendedIso.Items.Clear();
        foreach (var img in _unattendedDriveImages)
        {
            _cmbUnattendedIso.Items.Add(img.RelativePath);
        }
        if (_cmbUnattendedIso.Items.Count > 0) _cmbUnattendedIso.SelectedIndex = 0;

        _currentAssignments = (await _cli.ListUnattendedAsync(drive.DriveLetterOrMount, CurrentLangCode, SetLastCommand)).ToList();
        _lvUnattended.Items.Clear();
        foreach (var a in _currentAssignments)
        {
            var row = new ListViewItem(a.Image) { Tag = a };
            row.SubItems.Add(string.Join(", ", a.Templates));
            _lvUnattended.Items.Add(row);
        }
    }

    private UnattendedProfile BuildProfileFromForm()
    {
        var iso = _cmbUnattendedIso.SelectedItem?.ToString() ?? "/Windows11.iso";
        var family = _cmbUnattendedOs.SelectedIndex switch
        {
            1 => UnattendedOsFamily.Windows10,
            2 => UnattendedOsFamily.UbuntuAutoinstall,
            3 => UnattendedOsFamily.DebianPreseed,
            4 => UnattendedOsFamily.FedoraKickstart,
            _ => UnattendedOsFamily.Windows11
        };

        return new UnattendedProfile
        {
            TargetImagePath = iso,
            OsFamily = family,
            ComputerName = string.IsNullOrWhiteSpace(_txtUnattendedHost.Text) ? "CROKET-PC" : _txtUnattendedHost.Text.Trim(),
            Username = string.IsNullOrWhiteSpace(_txtUnattendedUser.Text) ? "croket" : _txtUnattendedUser.Text.Trim(),
            Password = string.IsNullOrWhiteSpace(_txtUnattendedPass.Text) ? "ChangeMe2026!" : _txtUnattendedPass.Text,
            Locale = string.IsNullOrWhiteSpace(_txtUnattendedLocale.Text) ? "es-ES" : _txtUnattendedLocale.Text.Trim(),
            KeyboardLayout = string.IsNullOrWhiteSpace(_txtUnattendedKb.Text) ? "es" : _txtUnattendedKb.Text.Trim(),
            ProductKey = string.IsNullOrWhiteSpace(_txtUnattendedKey.Text) ? null : _txtUnattendedKey.Text.Trim(),
            BypassWin11Requirements = _chkBypassWin11.Checked,
            EnableSsh = _chkEnableSsh.Checked
        };
    }

    private void ShowUnattendedScriptPreview()
    {
        var profile = BuildProfileFromForm();
        var generator = new UnattendedService(_loc);
        var content = generator.GenerateScriptContent(profile);

        using var preview = new Form
        {
            Text = $"/ventoy/scripts/{profile.GetDefaultScriptFileName()}",
            Size = new Size(680, 500),
            StartPosition = FormStartPosition.CenterParent,
            BackColor = VentoyTheme.BgCanvas,
            ForeColor = VentoyTheme.TextPrimary
        };
        var box = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            BackColor = VentoyTheme.BgSurface,
            ForeColor = VentoyTheme.AccentCyan,
            Font = VentoyTheme.MonoFont,
            Text = content
        };
        preview.Controls.Add(box);
        preview.ShowDialog(this);
    }

    private async Task RunCreateUnattendedAsync()
    {
        var drive = GetSelectedUnattendedDrive();
        if (drive is null || _cmbUnattendedIso.SelectedIndex < 0)
        {
            MessageBox.Show(IsEs ? "Selecciona un pendrive Ventoy y una imagen ISO." : "Select a Ventoy USB drive and an ISO image.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var profile = BuildProfileFromForm();
        SetBusy(true, IsEs ? "Generando plantilla desatendida..." : "Generating unattended template...");
        try
        {
            var res = await _cli.CreateUnattendedAsync(
                drive.DriveLetterOrMount,
                profile,
                _chkDryRun.Checked,
                CurrentLangCode,
                SetLastCommand);

            ShowOperationOutcome(res);
            await LoadUnattendedDriveStateAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RunRemoveUnattendedAsync()
    {
        var drive = GetSelectedUnattendedDrive();
        if (drive is null || _lvUnattended.SelectedItems.Count == 0 || _lvUnattended.SelectedItems[0].Tag is not UnattendedAssignment assignment)
        {
            return;
        }

        SetBusy(true, IsEs ? "Eliminando asignación desatendida..." : "Removing unattended assignment...");
        try
        {
            var res = await _cli.RemoveUnattendedAsync(
                drive.DriveLetterOrMount,
                assignment.Image,
                _chkDryRun.Checked,
                CurrentLangCode,
                SetLastCommand);

            ShowOperationOutcome(res);
            await LoadUnattendedDriveStateAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private UsbDriveInfo? GetSelectedInstallDrive() =>
        _cmbInstallDrive.SelectedIndex >= 0 && _cmbInstallDrive.SelectedIndex < _allDrives.Count
            ? _allDrives[_cmbInstallDrive.SelectedIndex]
            : null;

    private UsbDriveInfo? GetSelectedImagesDrive()
    {
        var installed = _allDrives.Where(d => d.IsVentoyInstalled).ToList();
        return _cmbImagesDrive.SelectedIndex >= 0 && _cmbImagesDrive.SelectedIndex < installed.Count
            ? installed[_cmbImagesDrive.SelectedIndex]
            : null;
    }

    private UsbDriveInfo? GetSelectedUnattendedDrive()
    {
        var installed = _allDrives.Where(d => d.IsVentoyInstalled).ToList();
        return _cmbUnattendedDrive.SelectedIndex >= 0 && _cmbUnattendedDrive.SelectedIndex < installed.Count
            ? installed[_cmbUnattendedDrive.SelectedIndex]
            : null;
    }

    private IProgress<OperationProgress> CreateUiProgress() =>
        new Progress<OperationProgress>(p =>
        {
            _progressBar.IsError = p.IsError;
            _progressBar.Value = p.Percentage;
            _lblStage.Text = p.Stage;
        });

    private void SetLastCommand(string cmd)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => _lblLastCli.Text = cmd);
        }
        else
        {
            _lblLastCli.Text = cmd;
        }
    }

    private void SetBusy(bool busy, string? stageText = null)
    {
        _isBusy = busy;
        _tabs.Enabled = !busy;
        _btnGlobalRefresh.Enabled = !busy;
        if (!busy)
        {
            if (_progressBar.Value == 100 && !_progressBar.IsError) return;
        }
        else
        {
            _progressBar.IsError = false;
            _progressBar.Value = 0;
            if (!string.IsNullOrWhiteSpace(stageText)) _lblStage.Text = stageText;
        }
    }

    private void ShowOperationOutcome(OperationResult res)
    {
        _progressBar.IsError = !res.Success;
        _progressBar.Value = 100;
        _lblStage.Text = res.Message;
        MessageBox.Show(
            res.Message,
            Text,
            MessageBoxButtons.OK,
            res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
    }

    private static void StyleCombo(ComboBox combo, int width)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.Width = width;
        combo.BackColor = VentoyTheme.BgInput;
        combo.ForeColor = VentoyTheme.TextPrimary;
    }

    private static void StyleTextBox(TextBox box, string defaultValue)
    {
        box.Width = 300;
        box.BackColor = VentoyTheme.BgInput;
        box.ForeColor = VentoyTheme.TextPrimary;
        box.Text = defaultValue;
    }

    private static void AddFormRow(TableLayoutPanel grid, int row, string labelText, Control control)
    {
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            ForeColor = VentoyTheme.TextMuted,
            Margin = new Padding(0, 8, 12, 8)
        };
        control.Margin = new Padding(0, 4, 0, 8);
        grid.Controls.Add(lbl, 0, row);
        grid.Controls.Add(control, 1, row);
    }

    private string? PromptTextDialog(string title, string prompt, string initialValue)
    {
        using var form = new Form
        {
            Text = title,
            Size = new Size(460, 175),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = VentoyTheme.BgCanvas,
            ForeColor = VentoyTheme.TextPrimary
        };

        var lbl = new Label { Text = prompt, Left = 16, Top = 14, Width = 410, AutoSize = false, Height = 36, ForeColor = VentoyTheme.TextMuted };
        var txt = new TextBox { Left = 16, Top = 56, Width = 410, BackColor = VentoyTheme.BgInput, ForeColor = VentoyTheme.TextPrimary, Text = initialValue };
        var ok = VentoyTheme.CreatePrimaryButton("OK");
        ok.Left = 266;
        ok.Top = 94;
        ok.DialogResult = DialogResult.OK;
        var cancel = VentoyTheme.CreateSecondaryButton(IsEs ? "Cancelar" : "Cancel");
        cancel.Left = 342;
        cancel.Top = 94;
        cancel.DialogResult = DialogResult.Cancel;

        form.Controls.AddRange([lbl, txt, ok, cancel]);
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        return form.ShowDialog(this) == DialogResult.OK ? txt.Text.Trim() : null;
    }
}
