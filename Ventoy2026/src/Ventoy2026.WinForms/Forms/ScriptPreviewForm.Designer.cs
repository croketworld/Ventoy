#nullable enable
using System.ComponentModel;
using Ventoy2026.WinForms.Theme;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class ScriptPreviewForm
{
    private IContainer? components;
    private SplitContainer _splitContainer = null!;
    private Label _lblSubtitle = null!;
    private Button _btnCopy = null!;
    private Button _btnClose = null!;
    private TextBox _txtContent = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components is not null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new Container();
        _splitContainer = new SplitContainer();
        _lblSubtitle = new Label();
        _btnCopy = VentoyTheme.CreateSecondaryButton("Copiar");
        _btnClose = VentoyTheme.CreatePrimaryButton("Cerrar");
        _txtContent = new TextBox();

        ((ISupportInitialize)_splitContainer).BeginInit();
        _splitContainer.Panel1.SuspendLayout();
        _splitContainer.Panel2.SuspendLayout();
        _splitContainer.SuspendLayout();
        SuspendLayout();

        // _splitContainer
        _splitContainer.Dock = DockStyle.Fill;
        _splitContainer.Orientation = Orientation.Horizontal;
        _splitContainer.FixedPanel = FixedPanel.Panel1;
        _splitContainer.SplitterDistance = 52;
        _splitContainer.SplitterWidth = 4;
        _splitContainer.BackColor = VentoyTheme.BorderSubtle;
        _splitContainer.Panel1.BackColor = VentoyTheme.BgSurface;
        _splitContainer.Panel1.Padding = new Padding(12, 8, 12, 8);
        _splitContainer.Panel2.BackColor = VentoyTheme.BgCanvas;
        _splitContainer.Panel2.Padding = new Padding(12);

        // Header toolbar inside Panel1
        var headerBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        _btnClose.DialogResult = DialogResult.OK;
        _btnClose.Margin = new Padding(8, 0, 0, 0);
        _btnCopy.Margin = new Padding(8, 0, 0, 0);

        _lblSubtitle.Dock = DockStyle.Left;
        _lblSubtitle.AutoSize = true;
        _lblSubtitle.ForeColor = VentoyTheme.TextMuted;
        _lblSubtitle.Padding = new Padding(0, 8, 0, 0);

        headerBar.Controls.Add(_btnClose);
        headerBar.Controls.Add(_btnCopy);
        _splitContainer.Panel1.Controls.Add(headerBar);
        _splitContainer.Panel1.Controls.Add(_lblSubtitle);

        // _txtContent inside Panel2
        _txtContent.Dock = DockStyle.Fill;
        _txtContent.Multiline = true;
        _txtContent.ReadOnly = true;
        _txtContent.ScrollBars = ScrollBars.Both;
        _txtContent.WordWrap = false;
        _txtContent.BackColor = VentoyTheme.BgSurface;
        _txtContent.ForeColor = VentoyTheme.AccentCyan;
        _txtContent.Font = VentoyTheme.MonoFont;
        _txtContent.BorderStyle = BorderStyle.FixedSingle;
        _splitContainer.Panel2.Controls.Add(_txtContent);

        // ScriptPreviewForm
        AcceptButton = _btnClose;
        CancelButton = _btnClose;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = VentoyTheme.BgCanvas;
        ForeColor = VentoyTheme.TextPrimary;
        Font = VentoyTheme.BodyFont;
        ClientSize = new Size(760, 520);
        MinimumSize = new Size(560, 360);
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(_splitContainer);

        _splitContainer.Panel1.ResumeLayout(false);
        _splitContainer.Panel1.PerformLayout();
        _splitContainer.Panel2.ResumeLayout(false);
        _splitContainer.Panel2.PerformLayout();
        ((ISupportInitialize)_splitContainer).EndInit();
        _splitContainer.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion
}
