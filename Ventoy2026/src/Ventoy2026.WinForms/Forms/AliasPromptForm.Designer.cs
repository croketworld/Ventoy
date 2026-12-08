#nullable enable
using System.ComponentModel;
using Ventoy2026.WinForms.Theme;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class AliasPromptForm
{
    private IContainer? components;
    private SplitContainer _splitContainer = null!;
    private Label _lblPrompt = null!;
    private TextBox _txtInput = null!;
    private Button _btnOk = null!;
    private Button _btnCancel = null!;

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
        _lblPrompt = new Label();
        _txtInput = new TextBox();
        _btnOk = VentoyTheme.CreatePrimaryButton("OK");
        _btnCancel = VentoyTheme.CreateSecondaryButton("Cancelar");

        ((ISupportInitialize)_splitContainer).BeginInit();
        _splitContainer.Panel1.SuspendLayout();
        _splitContainer.Panel2.SuspendLayout();
        _splitContainer.SuspendLayout();
        SuspendLayout();

        // _splitContainer
        _splitContainer.Dock = DockStyle.Fill;
        _splitContainer.Orientation = Orientation.Horizontal;
        _splitContainer.FixedPanel = FixedPanel.Panel2;
        _splitContainer.IsSplitterFixed = true;
        _splitContainer.SplitterDistance = 104;
        _splitContainer.SplitterWidth = 2;
        _splitContainer.BackColor = VentoyTheme.BorderSubtle;
        _splitContainer.Panel1.BackColor = VentoyTheme.BgCanvas;
        _splitContainer.Panel1.Padding = new Padding(16, 14, 16, 10);
        _splitContainer.Panel2.BackColor = VentoyTheme.BgSurface;
        _splitContainer.Panel2.Padding = new Padding(12, 8, 12, 8);

        // Panel1: prompt + input
        _lblPrompt.Dock = DockStyle.Top;
        _lblPrompt.Height = 36;
        _lblPrompt.ForeColor = VentoyTheme.TextMuted;

        _txtInput.Dock = DockStyle.Bottom;
        _txtInput.BackColor = VentoyTheme.BgInput;
        _txtInput.ForeColor = VentoyTheme.TextPrimary;
        _txtInput.Font = VentoyTheme.BodyFont;

        _splitContainer.Panel1.Controls.Add(_txtInput);
        _splitContainer.Panel1.Controls.Add(_lblPrompt);

        // Panel2: OK / Cancel actions
        var actionBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        _btnOk.DialogResult = DialogResult.OK;
        _btnOk.Margin = new Padding(8, 0, 0, 0);
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Margin = new Padding(8, 0, 0, 0);

        actionBar.Controls.Add(_btnCancel);
        actionBar.Controls.Add(_btnOk);
        _splitContainer.Panel2.Controls.Add(actionBar);

        // AliasPromptForm
        AcceptButton = _btnOk;
        CancelButton = _btnCancel;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = VentoyTheme.BgCanvas;
        ForeColor = VentoyTheme.TextPrimary;
        Font = VentoyTheme.BodyFont;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 162);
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
