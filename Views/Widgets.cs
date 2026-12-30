using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace BibliothequeITBS.Views;

/// <summary>Bouton arrondi, avec une icône facultative.</summary>
internal sealed class ModernButton : Button
{
    private bool hover, down, keyboard;

    /// <summary>Dessin ajouté par-dessus le bouton (compteur de la cloche).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Graphics>? PaintExtra { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Icon24 Icon { get; set; }

    /// <summary>Icône placée après le texte (bouton « Suivant »).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IconAfter { get; set; }

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseMnemonic = false;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Tab) { keyboard = true; Invalidate(); } base.OnKeyUp(e); }
    protected override void OnLostFocus(EventArgs e) { keyboard = false; base.OnLostFocus(e); }

    public override Size GetPreferredSize(Size proposed)
    {
        var text = TextRenderer.MeasureText(Text, Font);
        return new Size(text.Width + Padding.Horizontal + (Icon == Icon24.None ? 4 : 24), Math.Max(38, text.Height + 14));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        bool white = BackColor.ToArgb() == Color.White.ToArgb();
        var parent = Parent?.BackColor ?? Color.White;
        bool flat = BackColor.ToArgb() == parent.ToArgb() && !white;            // menu latéral
        var fill = !Enabled ? (white ? Color.White : Color.FromArgb(203, 207, 222))
            : white ? (down ? Theme.Mix(Theme.Soft, Theme.Primary, 0.12f) : hover ? Theme.Soft : Color.White)
            : flat ? (hover ? Theme.Mix(BackColor, Color.White, 0.09f) : BackColor)
            : Theme.Mix(BackColor, down ? Color.Black : Color.White, down ? 0.12f : hover ? 0.12f : 0f);
        var fore = Enabled ? ForeColor : white ? Color.FromArgb(170, 176, 190) : Color.White;

        var body = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Color? border = white ? (hover && Enabled ? Theme.Mix(Theme.Primary, Color.White, 0.5f) : Theme.Line) : null;
        Theme.FillRounded(g, body, 9, fill, border);
        if (Focused && keyboard)          // repère visible seulement lors de la navigation au clavier
        {
            using var ring = new Pen(white ? Theme.Primary : Color.White, 1.5f);
            using var path = Theme.Rounded(RectangleF.Inflate(body, -2.5f, -2.5f), 7);
            g.DrawPath(ring, path);
        }

        const int size = 17, gap = 8;
        int icon = Icon == Icon24.None ? 0 : size;
        if (icon > 0 && Text.Length == 0)
        {
            Icons.Draw(g, Icon, new RectangleF((Width - 21) / 2f, (Height - 21) / 2f, 21, 21), fore);
            PaintExtra?.Invoke(g);
            return;
        }
        const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
        int width = Math.Min(TextRenderer.MeasureText(g, Text, Font, new Size(int.MaxValue, int.MaxValue), flags & ~TextFormatFlags.EndEllipsis).Width, Width - 10 - (icon > 0 ? icon + gap : 0));
        int total = width + (icon > 0 ? icon + gap : 0);
        int x = TextAlign == ContentAlignment.MiddleLeft ? Padding.Left : (Width - total) / 2;
        int textX = icon > 0 && !IconAfter ? x + icon + gap : x;
        if (icon > 0)
            Icons.Draw(g, Icon, new RectangleF(IconAfter ? x + width + gap : x, (Height - icon) / 2f, icon, icon), fore, 2.2f);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(textX, 0, width + 2, Height), fore, flags);
        PaintExtra?.Invoke(g);
    }
}

/// <summary>Carte blanche aux coins arrondis, avec une ombre légère.</summary>
internal class CardPanel : Panel
{
    private bool hover;

    /// <summary>Carte cliquable : le contour change de couleur au survol.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Clickable { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Accent { get; set; } = Theme.Primary;

    /// <summary>Dessin propre à la carte (icône, bandeau...).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Graphics>? Decor { get; set; }

    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is null) return;
        e.Control.MouseEnter += (_, _) => UpdateHover();
        e.Control.MouseLeave += (_, _) => UpdateHover();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); UpdateHover(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); UpdateHover(); }

    private void UpdateHover()
    {
        if (!Clickable || IsDisposed) return;
        bool now = ClientRectangle.Contains(PointToClient(Cursor.Position));
        if (now == hover) return;
        hover = now;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Color.White);
        var body = new RectangleF(1, 1, Width - 3, Height - 5);
        for (int i = 3; i >= 1; i--)
        {
            using var shadow = new SolidBrush(Color.FromArgb(7, 30, 27, 75));
            using var path = Theme.Rounded(new RectangleF(body.X, body.Y + i, body.Width, body.Height), 14);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPath(shadow, path);
        }
        Theme.FillRounded(g, body, 14, BackColor, hover ? Accent : Theme.Line, hover ? 1.8f : 1f);
        Decor?.Invoke(g);
    }
}

/// <summary>Cadre arrondi autour d'un champ de saisie ; il se colore quand le champ est actif.</summary>
internal sealed class InputFrame : Panel
{
    private readonly Control input;
    private readonly Icon24 icon;

    public InputFrame(Control field, Rectangle bounds, Icon24 leftIcon = Icon24.None)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        input = field;
        icon = leftIcon;
        BackColor = Color.White;
        Bounds = bounds;
        int left = icon == Icon24.None ? 11 : 38;
        var inner = new Rectangle(left, 4, bounds.Width - left - 7, bounds.Height - 8);

        switch (field)
        {
            case TextBox box:
                box.BorderStyle = BorderStyle.None;
                if (box.Multiline) box.Bounds = new Rectangle(left, 8, inner.Width, bounds.Height - 16);
                else box.Bounds = new Rectangle(left, (bounds.Height - box.PreferredHeight) / 2, inner.Width, box.PreferredHeight);
                Controls.Add(box);
                break;
            case NumericUpDown number:
                number.BorderStyle = BorderStyle.None;
                number.Bounds = new Rectangle(left, (bounds.Height - number.PreferredHeight) / 2, inner.Width, number.PreferredHeight);
                Controls.Add(number);
                break;
            default:                                   // liste ou date : la bordure Windows est masquée
                if (field is ComboBox combo) combo.FlatStyle = FlatStyle.Flat;
                var clip = new Panel { BackColor = Color.White };
                field.Location = new Point(-3, -3);
                field.Width = inner.Width + 6;
                clip.Controls.Add(field);
                Controls.Add(clip);
                void Place()
                {
                    var h = Math.Min(field.Height - 6, bounds.Height - 6);
                    clip.Bounds = new Rectangle(left - 2, (bounds.Height - h) / 2, inner.Width + 2, h);
                }
                field.SizeChanged += (_, _) => Place();
                Place();
                break;
        }
        field.GotFocus += (_, _) => Invalidate();
        field.LostFocus += (_, _) => Invalidate();
        field.Enter += (_, _) => Invalidate();
        field.Leave += (_, _) => Invalidate();
        Click += (_, _) => input.Focus();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Color.White);
        bool active = input.ContainsFocus;
        Theme.FillRounded(e.Graphics, new RectangleF(1, 1, Width - 3, Height - 3), 9, Color.White,
            active ? Theme.Primary : Color.FromArgb(210, 215, 230), active ? 1.8f : 1.2f);
        Icons.Draw(e.Graphics, icon, new RectangleF(12, (Height - 17) / 2f, 17, 17), active ? Theme.Primary : Theme.Muted);
    }
}

/// <summary>Pastille ou encadré coloré ; BackColor donne la couleur du fond.</summary>
internal sealed class Pill : Label
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Icon24 Icon { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Radius { get; set; } = 13;

    public Pill()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
        UseMnemonic = false;
        TextAlign = ContentAlignment.MiddleCenter;
        Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
    }

    public void SetColors((Color Text, Color Fill) colors) { ForeColor = colors.Text; BackColor = colors.Fill; }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Color.White);
        Theme.FillRounded(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), Radius, BackColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        int left = 10;
        if (Icon != Icon24.None)
        {
            Icons.Draw(e.Graphics, Icon, new RectangleF(14, (Height - 20) / 2f, 20, 20), ForeColor);
            left = 44;
        }
        var align = TextAlign == ContentAlignment.MiddleCenter && Icon == Icon24.None ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
        var area = new Rectangle(left, 2, Width - left - 10, Height - 4);
        var size = TextRenderer.MeasureText(e.Graphics, Text, Font, new Size(area.Width, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        if (size.Height < area.Height) { area.Y += (area.Height - size.Height) / 2; area.Height = size.Height; }
        TextRenderer.DrawText(e.Graphics, Text, Font, area, ForeColor, align | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Tableau sans le cadre pointillé de sélection de Windows.</summary>
internal sealed class ModernGrid : DataGridView
{
    protected override bool ShowFocusCues => false;
}
