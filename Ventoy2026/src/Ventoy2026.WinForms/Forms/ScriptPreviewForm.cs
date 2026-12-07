using System.Runtime.InteropServices;

namespace Ventoy2026.WinForms.Forms;

/// <summary>
/// Read-only monospace code viewer modal for /ventoy/ventoy.json and unattended templates.
/// </summary>
public sealed partial class ScriptPreviewForm : Form
{
    private readonly bool _isSpanish;

    public ScriptPreviewForm(string title, string subtitle, string content, bool isSpanish)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(content);

        _isSpanish = isSpanish;
        InitializeComponent();

        Text = title;
        _lblSubtitle.Text = subtitle;
        _txtContent.Text = content;
        _btnCopy.Text = _isSpanish ? "Copiar al portapapeles" : "Copy to clipboard";
        _btnClose.Text = _isSpanish ? "Cerrar" : "Close";

        _btnCopy.Click += OnCopyClick;
    }

    private void OnCopyClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_txtContent.Text))
        {
            return;
        }

        if (TryCopyToClipboard(_txtContent.Text))
        {
            _btnCopy.Text = _isSpanish ? "✓ Copiado" : "✓ Copied";
        }
    }

    private static bool TryCopyToClipboard(string text)
    {
        try { Clipboard.SetText(text); }
        catch (ExternalException) { return false; }
        catch (ThreadStateException) { return false; }
        return true;
    }
}
