namespace Ventoy2026.WinForms.Forms;

/// <summary>
/// Clean modal prompt used to edit Ventoy boot menu display aliases.
/// </summary>
public sealed partial class AliasPromptForm : Form
{
    public AliasPromptForm(string title, string prompt, string initialValue, bool isSpanish)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(prompt);

        InitializeComponent();

        Text = title;
        _lblPrompt.Text = prompt;
        _txtInput.Text = initialValue ?? string.Empty;
        _btnOk.Text = "OK";
        _btnCancel.Text = isSpanish ? "Cancelar" : "Cancel";
    }

    public string EnteredValue => _txtInput.Text.Trim();
}
