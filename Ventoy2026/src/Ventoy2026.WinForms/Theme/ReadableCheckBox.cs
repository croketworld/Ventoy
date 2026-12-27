using System.Windows.Forms.VisualStyles;

namespace Ventoy2026.WinForms.Theme;

/// <summary>Check box whose text can still be read when it is disabled: Windows writes it almost black on the dark background.</summary>
internal sealed class ReadableCheckBox : CheckBox
{
    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Enabled)
        {
            base.OnPaint(e);
            return;
        }

        OnPaintBackground(e);
        var state = Checked ? CheckBoxState.CheckedDisabled : CheckBoxState.UncheckedDisabled;
        var box = CheckBoxRenderer.GetGlyphSize(e.Graphics, state);
        CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(0, (Height - box.Height) / 2), state);
        var left = box.Width + LogicalToDeviceUnits(3);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(left, 0, Width - left, Height), VentoyTheme.TextMuted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}
