using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.WinForms.Services;

namespace Ventoy2026.WinForms.Forms;

/// <summary>
/// Core shell for Ventoy 2026 Desktop (WinForms).
/// Decomposed into SOLID feature partials (Install, Update, Images, Unattended, CatalogAndLanguages, Localization, Help)
/// with full Designer separation and atomic 1-line try blocks.
/// </summary>
public sealed partial class MainForm : Form
{
    private readonly VentoyCliClient _cli;
    private readonly LocalizationService _loc;
    private List<UsbDriveInfo> _allDrives = [];
    private Icon? _customIcon;
    private bool _isBusy;

    public MainForm(VentoyCliClient cli, LocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(cli);
        ArgumentNullException.ThrowIfNull(localization);

        _cli = cli;
        _loc = localization;

        InitializeComponent();
        LoadWindowIcon();
        WireAllEvents();
        PopulateLanguageSelectors();
        ApplyLocalization();

        Shown += async (_, _) => await RefreshAllStateAsync();
    }

    private string CurrentLocaleCode => _loc.CurrentLocaleCode;
    private bool IsEs => _loc.CurrentLanguage == AppLanguage.Spanish;

    private void WireAllEvents()
    {
        _btnGlobalRefresh.Click += async (_, _) => await RefreshAllStateAsync();
        WireLocalizationEvents();
        WireInstallEvents();
        WireUpdateEvents();
        WireImagesEvents();
        WireUnattendedEvents();
        WireCatalogEvents();
        WireHelpEvents();
    }

    private async Task RefreshAllStateAsync()
    {
        if (_isBusy)
        {
            return;
        }

        await RunBusyAsync(
            IsEs ? "Escaneando pendrives USB..." : "Scanning connected USB drives...",
            RefreshDrivesAndTabsAsync);
    }

    private async Task RefreshDrivesAndTabsAsync()
    {
        _allDrives = [];
        _allDrives = [.. await ReadOrWarnAsync(_cli.ListDrivesAsync(installedOnly: false, CurrentLocaleCode, SetLastCommand))];

        BindInstallDrives();
        BindUpdateDrives();
        BindImagesDrives();
        BindUnattendedDrives();
        BindCatalogDrives();

        await LoadSelectedImagesDriveAsync();
        await LoadUnattendedDriveStateAsync();
        await LoadCatalogItemsAsync();
    }

    /// <summary>Waits for a list. If it cannot be read, it says why.</summary>
    private async Task<IReadOnlyList<T>> ReadOrWarnAsync<T>(Task<IReadOnlyList<T>> reading)
    {
        try
        {
            return await reading;
        }
        catch (VentoyConfigurationException exception)
        {
            MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return [];
        }
    }

    /// <summary>On a small screen, the footer would end up behind the taskbar.</summary>
    /// <param name="e">Event.</param>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var screen = Screen.FromControl(this).WorkingArea;
        Size = new Size(Math.Min(Width, screen.Width), Math.Min(Height, screen.Height));
        Location = new Point(screen.Left + ((screen.Width - Width) / 2), screen.Top + ((screen.Height - Height) / 2));
    }

    /// <inheritdoc />
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (_isBusy && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            MessageBox.Show(this, _loc.T("install.wait"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        base.OnFormClosing(e);
    }

    private async Task RunBusyAsync(string stageText, Func<Task> operation)
    {
        SetBusy(true, stageText);
        try { await operation(); }
        finally { SetBusy(false); }
    }

    private void LoadWindowIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.ico");
        if (!File.Exists(iconPath))
        {
            return;
        }

        _customIcon?.Dispose();
        _customIcon = TryLoadIcon(iconPath);
        if (_customIcon is not null)
        {
            Icon = _customIcon;
        }
    }

    private static Icon? TryLoadIcon(string iconPath)
    {
        try { return new Icon(iconPath); }
        catch (IOException) { return null; }
        catch (ArgumentException) { return null; }
    }

    private List<UsbDriveInfo> GetInstalledDrives() =>
        _allDrives.Where(d => d.IsVentoyInstalled).ToList();

    private Progress<OperationProgress> CreateUiProgress() =>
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
            return;
        }

        _progressBar.IsError = false;
        _progressBar.Value = 0;
        if (!string.IsNullOrWhiteSpace(stageText))
        {
            _lblStage.Text = stageText;
        }
    }

    private void ShowOperationOutcome(OperationResult res)
    {
        _progressBar.IsError = !res.Success;
        _progressBar.Value = 100;
        _lblStage.Text = res.Message.Split('\n')[0];
        var text = res.GeneratedPassword is null
            ? res.Message
            : $"{res.Message}\n\n{_loc.T("unattended.generated_password", res.GeneratedPassword)}";
        MessageBox.Show(
            this,
            text,
            Text,
            MessageBoxButtons.OK,
            res.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
    }
}
