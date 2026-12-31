#nullable enable
using System.ComponentModel;
using Ventoy2026.Core.Models;
using Ventoy2026.WinForms.Theme;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private IContainer? components;

    // Root SplitContainer (Panel1 = Header + Tabs workspace, Panel2 = Live Progress & CLI dock)
    private SplitContainer _shellSplit = null!;
    private Panel _headerPanel = null!;
    private Label _lblTitle = null!;
    private LinkLabel _lnkWebsite = null!;
    private ComboBox _cmbLanguage = null!;
    private CheckBox _chkDryRun = null!;
    private Button _btnGlobalRefresh = null!;

    // Main TabControl (6 feature tabs)
    private TabControl _tabs = null!;
    private TabPage _tabInstall = null!;
    private TabPage _tabUpdate = null!;
    private TabPage _tabImages = null!;
    private TabPage _tabUnattended = null!;
    private TabPage _tabCatalog = null!;
    private TabPage _tabHelp = null!;

    // Tab 1: Install (SplitContainer: Panel1 = 7-step form, Panel2 = CLI preview + execute)
    private SplitContainer _installSplit = null!;
    private ComboBox _cmbInstallDrive = null!;
    private ComboBox _cmbPartition = null!;
    private ComboBox _cmbFileSystem = null!;
    private ComboBox _cmbCluster = null!;
    private CheckBox _chkReserveSpace = null!;
    private TextBox _txtReserveSize = null!;
    private CheckBox _chkAlign4K = null!;
    private Label _lblInstallPreview = null!;
    private Button _btnInstallRun = null!;

    // Tab 2: Update (SplitContainer: Panel1 = Installed USB list, Panel2 = Action bar)
    private SplitContainer _updateSplit = null!;
    private ListView _lvUpdateDrives = null!;
    private Button _btnUpdateSelected = null!;
    private Button _btnUpdateAll = null!;

    // Tab 3: Images & Boot Order (SplitContainer: Panel1 = Drive + Image list, Panel2 = Actions & menu config)
    private SplitContainer _imagesSplit = null!;
    private ComboBox _cmbImagesDrive = null!;
    private ListView _lvImages = null!;
    private Button _btnAddImage = null!;
    private Button _btnMoveUp = null!;
    private Button _btnMoveDown = null!;
    private Button _btnMoveTop = null!;
    private Button _btnSetDefault = null!;
    private Button _btnEditAlias = null!;
    private Button _btnRemoveImage = null!;
    private ComboBox _cmbMenuMode = null!;
    private NumericUpDown _numTimeout = null!;
    private Button _btnSaveOrder = null!;
    private Button _btnPreviewJson = null!;

    // Tab 4: Unattended Installations (SplitContainer: Panel1 = Profile form, Panel2 = Existing assignments)
    private SplitContainer _unattendedSplit = null!;
    private ComboBox _cmbUnattendedDrive = null!;
    private ComboBox _cmbUnattendedIso = null!;
    private ComboBox _cmbUnattendedOs = null!;
    private TextBox _txtUnattendedHost = null!;
    private TextBox _txtUnattendedUser = null!;
    private TextBox _txtUnattendedPass = null!;
    private TextBox _txtUnattendedLocale = null!;
    private TextBox _txtUnattendedKb = null!;
    private TextBox _txtUnattendedKey = null!;
    private CheckBox _chkBypassWin11 = null!;
    private CheckBox _chkEnableSsh = null!;
    private Button _btnUnattendedCreate = null!;
    private Button _btnUnattendedPreview = null!;
    private Button _btnUnattendedRemove = null!;
    private ListView _lvUnattended = null!;

    // Tab 5: Official ISO Catalog, IT Repair/Support ISO & Extensible Translations
    private SplitContainer _catalogSplit = null!;
    private ComboBox _cmbCatalogDrive = null!;
    private ComboBox _cmbCatalogCategory = null!;
    private ComboBox _cmbCatalogPosition = null!;
    private CheckedListBox _clbCatalogIsos = null!;
    private Button _btnCatalogDownload = null!;
    private CheckBox _chkIncludeSupportIso = null!;
    private Button _btnInstallRepairIso = null!;
    private ListBox _lstTranslations = null!;
    private Button _btnImportTranslation = null!;

    // Tab 6: Help & CLI Guide
    private TextBox _txtHelp = null!;

    // Bottom Dock (inside _shellSplit.Panel2)
    private ColoredProgressBar _progressBar = null!;
    private Label _lblStage = null!;
    private Label _lblLastCli = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _customIcon?.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new Container();

        _shellSplit = new SplitContainer();
        _headerPanel = new Panel();
        _lblTitle = new Label();
        _lnkWebsite = new LinkLabel();
        _cmbLanguage = new ComboBox();
        _chkDryRun = new CheckBox();
        _btnGlobalRefresh = VentoyTheme.CreateSecondaryButton("Refrescar USB");

        _tabs = new TabControl();
        _tabInstall = new TabPage();
        _tabUpdate = new TabPage();
        _tabImages = new TabPage();
        _tabUnattended = new TabPage();
        _tabCatalog = new TabPage();
        _tabHelp = new TabPage();

        _installSplit = new SplitContainer();
        _cmbInstallDrive = new ComboBox();
        _cmbPartition = new ComboBox();
        _cmbFileSystem = new ComboBox();
        _cmbCluster = new ComboBox();
        _chkReserveSpace = new CheckBox();
        _txtReserveSize = new TextBox();
        _chkAlign4K = new ReadableCheckBox();
        _lblInstallPreview = new Label();
        _btnInstallRun = VentoyTheme.CreatePrimaryButton("Instalar Ventoy");

        _updateSplit = new SplitContainer();
        _lvUpdateDrives = new ListView();
        _btnUpdateSelected = VentoyTheme.CreatePrimaryButton("Actualizar seleccionado");
        _btnUpdateAll = VentoyTheme.CreateSecondaryButton("Actualizar todos");

        _imagesSplit = new SplitContainer();
        _cmbImagesDrive = new ComboBox();
        _lvImages = new ListView();
        _btnAddImage = VentoyTheme.CreatePrimaryButton("+ Añadir imagen");
        _btnMoveUp = VentoyTheme.CreateSecondaryButton("↑ Subir");
        _btnMoveDown = VentoyTheme.CreateSecondaryButton("↓ Bajar");
        _btnMoveTop = VentoyTheme.CreateSecondaryButton("⬆ #1");
        _btnSetDefault = VentoyTheme.CreateSecondaryButton("★ Por defecto");
        _btnEditAlias = VentoyTheme.CreateSecondaryButton("Alias");
        _btnRemoveImage = VentoyTheme.CreateDangerButton("Eliminar");
        _cmbMenuMode = new ComboBox();
        _numTimeout = new NumericUpDown();
        _btnSaveOrder = VentoyTheme.CreatePrimaryButton("Guardar orden");
        _btnPreviewJson = VentoyTheme.CreateSecondaryButton("Ver ventoy.json");

        _unattendedSplit = new SplitContainer();
        _cmbUnattendedDrive = new ComboBox();
        _cmbUnattendedIso = new ComboBox();
        _cmbUnattendedOs = new ComboBox();
        _txtUnattendedHost = new TextBox();
        _txtUnattendedUser = new TextBox();
        _txtUnattendedPass = new TextBox();
        _txtUnattendedLocale = new TextBox();
        _txtUnattendedKb = new TextBox();
        _txtUnattendedKey = new TextBox();
        _chkBypassWin11 = new ReadableCheckBox();
        _chkEnableSsh = new ReadableCheckBox();
        _btnUnattendedCreate = VentoyTheme.CreatePrimaryButton("Generar y vincular");
        _btnUnattendedPreview = VentoyTheme.CreateSecondaryButton("Vista previa script");
        _btnUnattendedRemove = VentoyTheme.CreateDangerButton("Eliminar asignación");
        _lvUnattended = new ListView();

        _catalogSplit = new SplitContainer();
        _cmbCatalogDrive = new ComboBox();
        _cmbCatalogCategory = new ComboBox();
        _cmbCatalogPosition = new ComboBox();
        _clbCatalogIsos = new CheckedListBox();
        _btnCatalogDownload = VentoyTheme.CreatePrimaryButton("Descargar e insertar");
        _chkIncludeSupportIso = new CheckBox();
        _btnInstallRepairIso = VentoyTheme.CreateSecondaryButton("Instalar ISO Reparación IT");
        _lstTranslations = new ListBox();
        _btnImportTranslation = VentoyTheme.CreateSecondaryButton("Importar .json / .crkwtranslation");

        _txtHelp = new TextBox();
        _progressBar = new ColoredProgressBar();
        _lblStage = new Label();
        _lblLastCli = new Label();

        ((ISupportInitialize)_shellSplit).BeginInit();
        _shellSplit.SuspendLayout();
        SuspendLayout();

        ConfigureShellLayout();
        ConfigureHeaderPanel();
        ConfigureInstallTab();
        ConfigureUpdateTab();
        ConfigureImagesTab();
        ConfigureUnattendedTab();
        ConfigureCatalogTab();
        ConfigureHelpTab();
        ConfigureFooterDock();

        _tabs.Dock = DockStyle.Fill;
        _tabs.Padding = new Point(12, 6);
        _tabs.Controls.AddRange([_tabInstall, _tabUpdate, _tabImages, _tabUnattended, _tabCatalog, _tabHelp]);

        _shellSplit.Panel1.Controls.Add(_tabs);
        _shellSplit.Panel1.Controls.Add(_headerPanel);

        // MainForm window properties
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = VentoyTheme.BgCanvas;
        ForeColor = VentoyTheme.TextPrimary;
        Font = VentoyTheme.BodyFont;
        ClientSize = new Size(1120, 740);
        MinimumSize = new Size(980, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Ventoy 2026 by CroketWorld";
        Controls.Add(_shellSplit);

        ((ISupportInitialize)_shellSplit).EndInit();
        _shellSplit.ResumeLayout(false);
        ResumeLayout(false);
    }

    private void ConfigureShellLayout()
    {
        _shellSplit.Dock = DockStyle.Fill;
        _shellSplit.Orientation = Orientation.Horizontal;
        _shellSplit.FixedPanel = FixedPanel.Panel2;
        // Without its size here, the distance does not fit and the footer ends up cut.
        _shellSplit.Size = new Size(1120, 740);
        _shellSplit.SplitterDistance = 638;
        _shellSplit.SplitterWidth = 4;
        _shellSplit.BackColor = VentoyTheme.BorderSubtle;
        _shellSplit.Panel1.BackColor = VentoyTheme.BgCanvas;
        _shellSplit.Panel2.BackColor = VentoyTheme.BgSurface;
        _shellSplit.Panel2.Padding = new Padding(16, 10, 16, 10);
    }

    private void ConfigureHeaderPanel()
    {
        _headerPanel.Dock = DockStyle.Top;
        _headerPanel.Height = 64;
        _headerPanel.BackColor = VentoyTheme.BgSurface;
        _headerPanel.Padding = new Padding(16, 10, 16, 8);

        _lblTitle.Text = "Ventoy 2026 by CroketWorld";
        _lblTitle.Font = VentoyTheme.TitleFont;
        _lblTitle.ForeColor = VentoyTheme.TextPrimary;
        _lblTitle.AutoSize = true;
        _lblTitle.Location = new Point(16, 8);

        _lnkWebsite.Text = "https://croket.tech";
        _lnkWebsite.LinkColor = VentoyTheme.AccentCyan;
        _lnkWebsite.ActiveLinkColor = Color.White;
        _lnkWebsite.AutoSize = true;
        _lnkWebsite.Location = new Point(18, 36);

        var rightBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Color.Transparent
        };

        StyleCombo(_cmbLanguage, 170);
        _cmbLanguage.Margin = new Padding(0, 4, 12, 0);

        _chkDryRun.Text = "Dry-Run";
        _chkDryRun.AutoSize = true;
        _chkDryRun.ForeColor = VentoyTheme.AccentAmber;
        _chkDryRun.Margin = new Padding(0, 7, 12, 0);

        rightBar.Controls.AddRange([_cmbLanguage, _chkDryRun, _btnGlobalRefresh]);
        _headerPanel.Controls.AddRange([_lblTitle, _lnkWebsite, rightBar]);
    }

    private void ConfigureInstallTab()
    {
        _tabInstall.BackColor = VentoyTheme.BgCanvas;
        _tabInstall.Padding = new Padding(12);

        ConfigureSplitContainer(_installSplit, Orientation.Horizontal, FixedPanel.Panel2, 415);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            AutoScroll = true,
            BackColor = VentoyTheme.BgCanvas
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        StyleCombo(_cmbInstallDrive, 460);
        StyleCombo(_cmbPartition, 220);
        _cmbPartition.Items.AddRange(["MBR (por defecto)", "GPT"]);
        _cmbPartition.SelectedIndex = 0;

        StyleCombo(_cmbFileSystem, 220);
        _cmbFileSystem.Items.AddRange(["exFAT (por defecto)", "NTFS", "FAT32", "UDF"]);
        _cmbFileSystem.SelectedIndex = 0;

        StyleCombo(_cmbCluster, 220);
        foreach (var cluster in ClusterSizeOption.All)
        {
            _cmbCluster.Items.Add(cluster.DisplayLabel);
        }
        _cmbCluster.SelectedIndex = 0;

        var reserveFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        _chkReserveSpace.AutoSize = true;
        _chkReserveSpace.ForeColor = VentoyTheme.TextPrimary;
        _chkReserveSpace.Margin = new Padding(0, 6, 12, 0);
        StyleTextBox(_txtReserveSize, "1gb");
        _txtReserveSize.Width = 140;
        _txtReserveSize.Enabled = false;
        reserveFlow.Controls.AddRange([_chkReserveSpace, _txtReserveSize]);

        _chkAlign4K.Checked = true;
        _chkAlign4K.AutoSize = true;
        _chkAlign4K.ForeColor = VentoyTheme.TextPrimary;

        AddFormRow(grid, 0, "1. Pendrive destino:", _cmbInstallDrive);
        AddFormRow(grid, 1, "2. Tipo de partición:", _cmbPartition);
        AddFormRow(grid, 2, "3. Formato de disco:", _cmbFileSystem);
        AddFormRow(grid, 3, "4. Tamaño de cluster:", _cmbCluster);
        AddFormRow(grid, 4, "5. Preservar espacio:", reserveFlow);
        AddFormRow(grid, 5, "6. Alineación 4KB:", _chkAlign4K);

        _installSplit.Panel1.Controls.Add(grid);

        _lblInstallPreview.Dock = DockStyle.Fill;
        _lblInstallPreview.Font = VentoyTheme.MonoFont;
        _lblInstallPreview.ForeColor = VentoyTheme.AccentCyan;
        _lblInstallPreview.TextAlign = ContentAlignment.MiddleLeft;

        _btnInstallRun.Dock = DockStyle.Right;
        _btnInstallRun.Width = 220;

        _installSplit.Panel2.Padding = new Padding(12, 10, 12, 10);
        _installSplit.Panel2.BackColor = VentoyTheme.BgSurface;
        _installSplit.Panel2.Controls.Add(_lblInstallPreview);
        _installSplit.Panel2.Controls.Add(_btnInstallRun);

        _tabInstall.Controls.Add(_installSplit);
    }

    private void ConfigureUpdateTab()
    {
        _tabUpdate.BackColor = VentoyTheme.BgCanvas;
        _tabUpdate.Padding = new Padding(12);

        ConfigureSplitContainer(_updateSplit, Orientation.Horizontal, FixedPanel.Panel2, 430);

        ConfigureListView(_lvUpdateDrives);
        _lvUpdateDrives.Columns.Add("Unidad", 110);
        _lvUpdateDrives.Columns.Add("Pendrive", 340);
        _lvUpdateDrives.Columns.Add("Capacidad", 120);
        _lvUpdateDrives.Columns.Add("Ventoy", 140);
        _lvUpdateDrives.Columns.Add("Partición", 120);
        _updateSplit.Panel1.Controls.Add(_lvUpdateDrives);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8, 10, 8, 6),
            BackColor = VentoyTheme.BgSurface
        };
        _btnUpdateAll.Visible = false;
        _btnUpdateAll.Margin = new Padding(12, 0, 0, 0);
        actions.Controls.AddRange([_btnUpdateSelected, _btnUpdateAll]);
        _updateSplit.Panel2.Controls.Add(actions);

        _tabUpdate.Controls.Add(_updateSplit);
    }

    private void ConfigureImagesTab()
    {
        _tabImages.BackColor = VentoyTheme.BgCanvas;
        _tabImages.Padding = new Padding(12);

        ConfigureSplitContainer(_imagesSplit, Orientation.Vertical, FixedPanel.Panel2, 880);

        // Panel1: Drive selector + Images ListView
        var topDriveBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(0, 4, 0, 4)
        };
        StyleCombo(_cmbImagesDrive, 420);
        topDriveBar.Controls.Add(_cmbImagesDrive);

        ConfigureListView(_lvImages);
        _lvImages.Columns.Add("#", 44);
        _lvImages.Columns.Add("Ruta en pendrive", 260);
        _lvImages.Columns.Add("Alias", 180);
        _lvImages.Columns.Add("Tamaño", 95);
        _lvImages.Columns.Add("Def.", 65);

        _imagesSplit.Panel1.Controls.Add(_lvImages);
        _imagesSplit.Panel1.Controls.Add(topDriveBar);

        // Panel2: Order, alias & menu controls
        var sidePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(12),
            BackColor = VentoyTheme.BgSurface
        };

        StyleCombo(_cmbMenuMode, 240);
        _cmbMenuMode.Items.AddRange(["ListView", "TreeView"]);
        _cmbMenuMode.SelectedIndex = 0;

        _numTimeout.Minimum = 0;
        _numTimeout.Maximum = 300;
        _numTimeout.Width = 100;
        _numTimeout.BackColor = VentoyTheme.BgInput;
        _numTimeout.ForeColor = VentoyTheme.TextPrimary;

        foreach (var btn in new[] { _btnAddImage, _btnMoveUp, _btnMoveDown, _btnMoveTop, _btnSetDefault, _btnEditAlias, _btnRemoveImage, _btnSaveOrder, _btnPreviewJson })
        {
            btn.Width = 240;
            btn.AutoSize = false;
            btn.Margin = new Padding(0, 0, 0, 8);
        }

        sidePanel.Controls.AddRange([
            _btnAddImage, _btnMoveUp, _btnMoveDown, _btnMoveTop, _btnSetDefault, _btnEditAlias, _btnRemoveImage,
            _cmbMenuMode, _numTimeout, _btnSaveOrder, _btnPreviewJson
        ]);

        _imagesSplit.Panel2.Controls.Add(sidePanel);
        _tabImages.Controls.Add(_imagesSplit);
    }

    private void ConfigureUnattendedTab()
    {
        _tabUnattended.BackColor = VentoyTheme.BgCanvas;
        _tabUnattended.Padding = new Padding(12);

        ConfigureSplitContainer(_unattendedSplit, Orientation.Vertical, FixedPanel.None, 560);

        var formGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 12,
            AutoScroll = true,
            Padding = new Padding(6)
        };
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        StyleCombo(_cmbUnattendedDrive, 310);
        StyleCombo(_cmbUnattendedIso, 310);
        StyleCombo(_cmbUnattendedOs, 310);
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
        StyleTextBox(_txtUnattendedPass, string.Empty);
        _txtUnattendedPass.UseSystemPasswordChar = true;
        StyleTextBox(_txtUnattendedLocale, "es-ES");
        StyleTextBox(_txtUnattendedKb, "es");
        StyleTextBox(_txtUnattendedKey, string.Empty);

        _chkBypassWin11.Checked = true;
        _chkBypassWin11.AutoSize = true;
        _chkBypassWin11.ForeColor = VentoyTheme.TextPrimary;

        _chkEnableSsh.Checked = true;
        _chkEnableSsh.AutoSize = true;
        _chkEnableSsh.ForeColor = VentoyTheme.TextPrimary;

        AddFormRow(formGrid, 0, "Pendrive Ventoy:", _cmbUnattendedDrive);
        AddFormRow(formGrid, 1, "Imagen ISO:", _cmbUnattendedIso);
        AddFormRow(formGrid, 2, "Sistema / Plantilla:", _cmbUnattendedOs);
        AddFormRow(formGrid, 3, "Hostname:", _txtUnattendedHost);
        AddFormRow(formGrid, 4, "Usuario:", _txtUnattendedUser);
        AddFormRow(formGrid, 5, "Contraseña:", _txtUnattendedPass);
        AddFormRow(formGrid, 6, "Locale:", _txtUnattendedLocale);
        AddFormRow(formGrid, 7, "Teclado:", _txtUnattendedKb);
        AddFormRow(formGrid, 8, "Clave Windows:", _txtUnattendedKey);
        AddFormRow(formGrid, 9, "Windows 11 LabConfig:", _chkBypassWin11);
        AddFormRow(formGrid, 10, "OpenSSH Server:", _chkEnableSsh);

        var leftActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(4) };
        leftActions.Controls.AddRange([_btnUnattendedCreate, _btnUnattendedPreview]);

        _unattendedSplit.Panel1.Controls.Add(formGrid);
        _unattendedSplit.Panel1.Controls.Add(leftActions);

        // Panel2: Active auto_install assignments
        ConfigureListView(_lvUnattended);
        _lvUnattended.Columns.Add("Imagen ISO", 210);
        _lvUnattended.Columns.Add("Plantilla", 210);
        _lvUnattended.Columns.Add("Timeout", 70);

        var rightActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(4) };
        rightActions.Controls.Add(_btnUnattendedRemove);

        _unattendedSplit.Panel2.BackColor = VentoyTheme.BgSurface;
        _unattendedSplit.Panel2.Padding = new Padding(8);
        _unattendedSplit.Panel2.Controls.Add(_lvUnattended);
        _unattendedSplit.Panel2.Controls.Add(rightActions);

        _tabUnattended.Controls.Add(_unattendedSplit);
    }

    private void ConfigureCatalogTab()
    {
        _tabCatalog.BackColor = VentoyTheme.BgCanvas;
        _tabCatalog.Padding = new Padding(12);

        ConfigureSplitContainer(_catalogSplit, Orientation.Vertical, FixedPanel.None, 640);

        // Panel1: Phase 5A Official ISO Catalog (dropdown + multi-select + insertion order)
        var topFilters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(4)
        };
        StyleCombo(_cmbCatalogDrive, 220);
        StyleCombo(_cmbCatalogCategory, 170);
        _cmbCatalogCategory.Items.AddRange(["All", "Windows", "LinuxDesktop", "LinuxServer", "RescueIT", "CroketWorld"]);
        _cmbCatalogCategory.SelectedIndex = 0;

        StyleCombo(_cmbCatalogPosition, 150);
        _cmbCatalogPosition.Items.AddRange(["Top (#1)", "Bottom"]);
        _cmbCatalogPosition.SelectedIndex = 0;

        topFilters.Controls.AddRange([_cmbCatalogDrive, _cmbCatalogCategory, _cmbCatalogPosition]);

        _clbCatalogIsos.Dock = DockStyle.Fill;
        _clbCatalogIsos.CheckOnClick = true;
        _clbCatalogIsos.BackColor = VentoyTheme.BgSurface;
        _clbCatalogIsos.ForeColor = VentoyTheme.TextPrimary;
        _clbCatalogIsos.BorderStyle = BorderStyle.FixedSingle;

        var catBottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(4) };
        catBottom.Controls.Add(_btnCatalogDownload);

        _catalogSplit.Panel1.Controls.Add(_clbCatalogIsos);
        _catalogSplit.Panel1.Controls.Add(topFilters);
        _catalogSplit.Panel1.Controls.Add(catBottom);

        // Panel2: Phase 7/8 IT Repair + Support ISO & Phase 5B External Translations
        var rightStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1,
            BackColor = VentoyTheme.BgSurface,
            Padding = new Padding(12)
        };
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _chkIncludeSupportIso.Checked = true;
        _chkIncludeSupportIso.AutoSize = true;
        _chkIncludeSupportIso.ForeColor = VentoyTheme.TextPrimary;
        _chkIncludeSupportIso.Margin = new Padding(0, 4, 0, 8);

        _btnInstallRepairIso.Width = 340;
        _btnInstallRepairIso.AutoSize = false;
        _btnInstallRepairIso.Margin = new Padding(0, 0, 0, 14);

        _lstTranslations.Dock = DockStyle.Fill;
        _lstTranslations.BackColor = VentoyTheme.BgInput;
        _lstTranslations.ForeColor = VentoyTheme.TextPrimary;
        _lstTranslations.BorderStyle = BorderStyle.FixedSingle;
        _lstTranslations.HorizontalScrollbar = true;

        _btnImportTranslation.Width = 340;
        _btnImportTranslation.AutoSize = false;
        _btnImportTranslation.Margin = new Padding(0, 8, 0, 0);

        rightStack.Controls.Add(_chkIncludeSupportIso, 0, 0);
        rightStack.Controls.Add(_btnInstallRepairIso, 0, 1);
        rightStack.Controls.Add(_lstTranslations, 0, 2);
        rightStack.Controls.Add(_btnImportTranslation, 0, 3);

        _catalogSplit.Panel2.Controls.Add(rightStack);
        _tabCatalog.Controls.Add(_catalogSplit);
    }

    private void ConfigureHelpTab()
    {
        _tabHelp.BackColor = VentoyTheme.BgCanvas;
        _tabHelp.Padding = new Padding(12);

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

    private void ConfigureFooterDock()
    {
        _progressBar.Dock = DockStyle.Top;
        _progressBar.Height = 22;

        _lblStage.Dock = DockStyle.Top;
        _lblStage.Height = 22;
        _lblStage.ForeColor = VentoyTheme.TextPrimary;
        _lblStage.Text = "Listo";

        _lblLastCli.Dock = DockStyle.Bottom;
        _lblLastCli.Height = 22;
        _lblLastCli.Font = VentoyTheme.MonoFont;
        _lblLastCli.ForeColor = VentoyTheme.TextMuted;
        _lblLastCli.Text = "ventoy2026 --version";

        _shellSplit.Panel2.Controls.AddRange([_lblLastCli, _lblStage, _progressBar]);
    }

    private static void ConfigureSplitContainer(
        SplitContainer split,
        Orientation orientation,
        FixedPanel fixedPanel,
        int splitterDistance)
    {
        ((ISupportInitialize)split).BeginInit();
        split.Size = new Size(1180, 620);
        split.Dock = DockStyle.Fill;
        split.Orientation = orientation;
        split.FixedPanel = fixedPanel;
        split.Panel1MinSize = 120;
        split.Panel2MinSize = 80;
        split.SplitterDistance = splitterDistance;
        split.SplitterWidth = 5;
        split.BackColor = VentoyTheme.BorderSubtle;
        split.Panel1.BackColor = VentoyTheme.BgCanvas;
        split.Panel2.BackColor = VentoyTheme.BgCanvas;
        ((ISupportInitialize)split).EndInit();
    }

    private static void ConfigureListView(ListView listView)
    {
        listView.Dock = DockStyle.Fill;
        listView.View = View.Details;
        listView.FullRowSelect = true;
        listView.MultiSelect = false;
        listView.BackColor = VentoyTheme.BgSurface;
        listView.ForeColor = VentoyTheme.TextPrimary;
        listView.BorderStyle = BorderStyle.FixedSingle;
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
        box.Width = 310;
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

    #endregion
}
