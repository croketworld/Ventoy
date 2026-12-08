using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Ventoy2026.WinForms.Theme;

/// <summary>
/// Unified dark-mode design palette and custom smooth colored progress bar for Ventoy 2026 Desktop.
/// </summary>
public static class VentoyTheme
{
    public static readonly Color BgCanvas = Color.FromArgb(11, 17, 23);       // #0B1117
    public static readonly Color BgSurface = Color.FromArgb(14, 21, 30);      // #0E151E
    public static readonly Color BgInput = Color.FromArgb(19, 28, 39);        // #131C27
    public static readonly Color BgHover = Color.FromArgb(27, 38, 53);        // #1B2635
    public static readonly Color BorderSubtle = Color.FromArgb(30, 41, 55);   // #1E2937

    public static readonly Color TextPrimary = Color.FromArgb(230, 237, 243); // #E6EDF3
    public static readonly Color TextMuted = Color.FromArgb(148, 163, 184);   // #94A3B8
    public static readonly Color AccentCyan = Color.FromArgb(6, 182, 212);    // #06B6D4
    public static readonly Color AccentGreen = Color.FromArgb(16, 185, 129);  // #10B981
    public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);  // #F59E0B
    public static readonly Color AccentRed = Color.FromArgb(244, 63, 94);     // #F43F5E

    public static readonly Font TitleFont = new("Segoe UI", 12.5f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 10.5f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font BoldBodyFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font MonoFont = new("Consolas", 9f, FontStyle.Regular);

    public static Button CreatePrimaryButton(string text)
    {
        var btn = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = AccentCyan,
            ForeColor = Color.FromArgb(8, 15, 23),
            Font = BoldBodyFont,
            Height = 36,
            AutoSize = true,
            Padding = new Padding(14, 0, 14, 0),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    public static Button CreateSecondaryButton(string text)
    {
        var btn = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = BgInput,
            ForeColor = TextPrimary,
            Font = BodyFont,
            Height = 34,
            AutoSize = true,
            Padding = new Padding(10, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = BorderSubtle;
        btn.FlatAppearance.BorderSize = 1;
        return btn;
    }

    public static Button CreateDangerButton(string text)
    {
        var btn = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(65, 18, 28),
            ForeColor = Color.FromArgb(253, 164, 175),
            Font = BodyFont,
            Height = 34,
            AutoSize = true,
            Padding = new Padding(10, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = Color.FromArgb(136, 19, 55);
        btn.FlatAppearance.BorderSize = 1;
        return btn;
    }
}

/// <summary>
/// Custom double-buffered colored progress bar that transitions smoothly from Sky -> Cyan -> Emerald
/// (or Crimson on error), matching the console UX of Ventoy 2026.
/// </summary>
public sealed class ColoredProgressBar : Control
{
    private int _value;
    private bool _isError;

    public ColoredProgressBar()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        Height = 20;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, 0, 100);
            if (_value != clamped)
            {
                _value = clamped;
                Invalidate();
            }
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsError
    {
        get => _isError;
        set
        {
            if (_isError != value)
            {
                _isError = value;
                Invalidate();
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var bgBrush = new SolidBrush(VentoyTheme.BgInput);
        using var borderPen = new Pen(VentoyTheme.BorderSubtle);

        g.FillRectangle(bgBrush, rect);

        if (_value > 0)
        {
            var fillWidth = (int)Math.Round((Width - 2) * (_value / 100.0));
            var fillRect = new Rectangle(1, 1, Math.Max(2, fillWidth), Height - 2);
            var fillColor = _isError
                ? VentoyTheme.AccentRed
                : _value >= 100
                    ? VentoyTheme.AccentGreen
                    : _value >= 60
                        ? VentoyTheme.AccentCyan
                        : Color.FromArgb(56, 189, 248);

            using var fillBrush = new SolidBrush(fillColor);
            g.FillRectangle(fillBrush, fillRect);
        }

        g.DrawRectangle(borderPen, rect);

        var pctText = $"{_value}%";
        var textSize = g.MeasureString(pctText, VentoyTheme.MonoFont);
        var tx = (Width - textSize.Width) / 2f;
        var ty = (Height - textSize.Height) / 2f;
        using var textBrush = new SolidBrush(Color.White);
        g.DrawString(pctText, VentoyTheme.MonoFont, textBrush, tx, ty);
    }
}
