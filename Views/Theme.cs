using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;

namespace BibliothequeITBS.Views;

/// <summary>Charte graphique commune : couleurs, formes arrondies et style des tableaux.</summary>
internal static class Theme
{
    public static readonly Color Primary = Color.FromArgb(79, 70, 229);
    public static readonly Color Violet = Color.FromArgb(147, 51, 234);
    public static readonly Color Navy = Color.FromArgb(24, 23, 54);
    public static readonly Color Page = Color.FromArgb(245, 247, 251);
    public static readonly Color Line = Color.FromArgb(226, 229, 240);
    public static readonly Color Soft = Color.FromArgb(238, 242, 255);
    public static readonly Color Muted = Color.FromArgb(100, 116, 139);
    public static readonly Color Ink = Color.FromArgb(55, 65, 85);

    // Couleurs d'état (texte, fond), les mêmes sur tous les écrans
    public static readonly (Color Text, Color Fill) Good = (Color.FromArgb(22, 101, 52), Color.FromArgb(220, 252, 231));
    public static readonly (Color Text, Color Fill) Bad = (Color.FromArgb(153, 27, 27), Color.FromArgb(254, 226, 226));
    public static readonly (Color Text, Color Fill) Warn = (Color.FromArgb(146, 64, 14), Color.FromArgb(254, 243, 199));
    public static readonly (Color Text, Color Fill) Blue = (Color.FromArgb(67, 56, 202), Color.FromArgb(224, 231, 255));
    public static readonly (Color Text, Color Fill) Neutral = (Color.FromArgb(75, 85, 99), Color.FromArgb(233, 236, 241));

    /// <summary>Couleurs des cartes (livres, catégories, statistiques).</summary>
    public static readonly Color[] Accents =
    {
        Primary, Color.FromArgb(5, 150, 105), Color.FromArgb(217, 119, 6), Violet, Color.FromArgb(220, 70, 90), Color.FromArgb(2, 132, 199)
    };

    public static (Color Text, Color Fill) StateColors(string state) => state switch
    {
        "En attente" => Warn,
        "En cours" or "Confirmée" or "Non lue" => Blue,
        "Présent" or "Active" or "Actif" or "Disponible" => Good,
        "En retard" or "Expirée" => Bad,
        _ => Neutral
    };

    // ---------- Formes ----------

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d < 1) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRounded(Graphics g, RectangleF r, float radius, Color fill, Color? border = null, float width = 1f)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Rounded(r, radius);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (border is not { } color) return;
        using var pen = new Pen(color, width);
        g.DrawPath(pen, path);
    }

    public static void FillGradient(Graphics g, RectangleF r, float radius, Color from, Color to, float angle = 25f)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Rounded(r, radius);
        using var brush = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), from, to, angle);
        g.FillPath(brush, path);
    }

    /// <summary>Icône blanche ou colorée posée sur un carré arrondi.</summary>
    public static void IconTile(Graphics g, RectangleF r, Icon24 icon, Color color, bool solid = false)
    {
        FillRounded(g, r, r.Width * 0.28f, solid ? color : Mix(color, Color.White, 0.88f));
        Icons.Draw(g, icon, RectangleF.Inflate(r, -r.Width * 0.25f, -r.Height * 0.25f), solid ? Color.White : color);
    }

    public static Color Mix(Color a, Color b, float part) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * part), (int)(a.G + (b.G - a.G) * part), (int)(a.B + (b.B - a.B) * part));

    // ---------- Tableaux ----------

    private static readonly ConditionalWeakTable<DataGridView, object> styled = new();

    public static void StyleGrid(DataGridView g, Icon24 emptyIcon)
    {
        if (styled.TryGetValue(g, out _)) return;
        styled.Add(g, g);
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Color.White;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.GridColor = Color.FromArgb(238, 240, 246);
        g.RowHeadersVisible = false;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 46;
        g.RowTemplate.Height = 46;
        g.AllowUserToResizeRows = false;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White, SelectionBackColor = Color.White, ForeColor = Muted, SelectionForeColor = Muted,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), Padding = new Padding(8, 0, 4, 0), WrapMode = DataGridViewTriState.False
        };
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White, ForeColor = Ink, SelectionBackColor = Soft, SelectionForeColor = Navy,
            Font = new Font("Segoe UI", 9.5f), Padding = new Padding(8, 0, 4, 0)
        };

        // Les états sont affichés sous forme de pastilles, les alertes avec une icône
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null) return;
            var name = g.Columns[e.ColumnIndex].Name;
            var text = e.Value?.ToString() ?? "";
            if (name is "Statut" or "État")
            {
                e.PaintBackground(e.CellBounds, true);
                using var font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                var size = TextRenderer.MeasureText(text, font);
                var pill = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - 26) / 2, Math.Min(size.Width + 18, e.CellBounds.Width - 12), 25);
                var (fore, fill) = StateColors(text);
                FillRounded(e.Graphics, pill, 12, fill);
                TextRenderer.DrawText(e.Graphics, text, font, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (name == "Message")
            {
                e.PaintBackground(e.CellBounds, true);
                var (icon, color, start) = text.StartsWith('⚠') ? (Icon24.Alert, Accents[2], 1)
                    : text.StartsWith("📢") ? (Icon24.Send, Violet, 2) : (Icon24.Bell, Primary, 0);
                IconTile(e.Graphics, new RectangleF(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - 28) / 2, 28, 28), icon, color);
                var area = new Rectangle(e.CellBounds.X + 44, e.CellBounds.Y, e.CellBounds.Width - 48, e.CellBounds.Height - 1);
                TextRenderer.DrawText(e.Graphics, text[start..].Trim(), e.CellStyle!.Font, area, Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
        };

        // Tableau vide : une icône et une phrase plutôt qu'une grande zone blanche
        g.Paint += (_, e) =>
        {
            if (g.RowCount > 0) return;
            var x = g.ClientSize.Width / 2f;
            var y = Math.Max(70, g.ClientSize.Height / 2f - 70);
            IconTile(e.Graphics, new RectangleF(x - 32, y, 64, 64), emptyIcon, Primary);
            using var font = new Font("Segoe UI", 11);
            TextRenderer.DrawText(e.Graphics, g.Tag as string ?? "Rien à afficher pour le moment.", font,
                new Rectangle(20, (int)y + 76, g.ClientSize.Width - 40, 60), Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
        };
        g.Resize += (_, _) => { if (g.RowCount == 0) g.Invalidate(); };
    }
}
