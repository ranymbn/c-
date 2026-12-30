using BibliothequeITBS.Models;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace BibliothequeITBS.Views;

/// <summary>Plan vu de dessus d'une salle de 6 m × 6 m : 8 tables de 4 chaises, choix d'une chaise au clic.</summary>
public sealed class SeatMapControl : Control
{
    // Toutes les mesures sont en mètres
    private const float Room = 6f, TableW = 1.2f, TableH = 0.7f, Chair = 0.4f;

    // Centres des tables T1 à T8 (le bas au milieu reste libre pour l'entrée)
    private static readonly PointF[] Tables =
    {
        new(1.1f, 1.0f), new(3.0f, 1.0f), new(4.9f, 1.0f),
        new(1.1f, 2.9f), new(3.0f, 2.9f), new(4.9f, 2.9f),
        new(1.1f, 4.8f),                   new(4.9f, 4.8f)
    };

    private readonly Dictionary<(int Table, int Chair), Place> seats = new();
    private HashSet<long> taken = new(), mine = new();
    private bool slotValid = true;

    public Place? Selected { get; private set; }
    public event Action? SelectionChanged;
    public int FreeCount => seats.Values.Count(IsFree);

    public SeatMapControl()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
    }

    public void SetSeats(IEnumerable<Place> places, HashSet<long> takenIds, HashSet<long> myIds, bool valid)
    {
        seats.Clear();
        foreach (var p in places)
        {
            var parts = p.Number.TrimStart('T').Split('-');
            if (parts.Length == 2 && int.TryParse(parts[0], out var t) && int.TryParse(parts[1], out var c)
                && t is >= 1 and <= 8 && c is >= 1 and <= 4)
                seats[(t, c)] = p;
        }
        taken = takenIds; mine = myIds; slotValid = valid;
        Select(Selected is null ? null : seats.Values.FirstOrDefault(p => p.Id == Selected.Id && IsFree(p)));
    }

    public static string Describe(Place p)
    {
        var parts = p.Number.TrimStart('T').Split('-');
        return $"table {parts[0]}, chaise {parts[1]}";
    }

    private bool IsFree(Place p) => slotValid && !taken.Contains(p.Id);

    private void Select(Place? p)
    {
        Selected = p;
        Invalidate();
        SelectionChanged?.Invoke();
    }

    // ---------- Géométrie ----------

    private float Scale_ => Math.Min(Width - 20, Height - 60) / Room;
    private PointF Origin => new((Width - Room * Scale_) / 2, 8);

    private RectangleF ToPixels(float x, float y, float w, float h) =>
        new(Origin.X + x * Scale_, Origin.Y + y * Scale_, w * Scale_, h * Scale_);

    // Chaises 1 et 2 au-dessus de la table, 3 et 4 en dessous
    private RectangleF ChairBounds(int table, int chair)
    {
        var t = Tables[table - 1];
        float x = t.X + (chair is 1 or 3 ? -0.3f : 0.3f) - Chair / 2;
        float y = chair <= 2 ? t.Y - TableH / 2 - Chair - 0.04f : t.Y + TableH / 2 + 0.04f;
        return ToPixels(x, y, Chair, Chair);
    }

    private Place? SeatAt(Point point) =>
        seats.FirstOrDefault(s => ChairBounds(s.Key.Table, s.Key.Chair).Contains(point)).Value;

    // ---------- Souris ----------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = SeatAt(e.Location) is { } p && IsFree(p) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (SeatAt(e.Location) is { } p && IsFree(p)) Select(Selected?.Id == p.Id ? null : p);
    }

    // ---------- Dessin ----------

    private static readonly Color Free = Color.FromArgb(129, 140, 248), FreeFill = Color.FromArgb(224, 231, 255);
    private static readonly Color Grey = Color.FromArgb(200, 204, 210), GreyFill = Color.FromArgb(236, 238, 241);
    private static readonly Color Green = Color.FromArgb(30, 130, 90), GreenFill = Color.FromArgb(80, 190, 140);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Segoe UI", 9, FontStyle.Bold);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var text = new SolidBrush(Color.FromArgb(70, 85, 105));

        // Murs et entrée
        var walls = ToPixels(0, 0, Room, Room);
        using (var wall = new Pen(Grey, 2)) g.DrawRectangle(wall, walls.X, walls.Y, walls.Width, walls.Height);
        using (var door = new Pen(Free, 6))
            g.DrawLine(door, Origin.X + 2.5f * Scale_, walls.Bottom, Origin.X + 3.5f * Scale_, walls.Bottom);
        g.DrawString("Entrée", font, text, ToPixels(2.5f, 5.6f, 1, 0.3f), center);

        for (int table = 1; table <= 8; table++)
        {
            var c = Tables[table - 1];
            var top = ToPixels(c.X - TableW / 2, c.Y - TableH / 2, TableW, TableH);
            DrawRounded(g, top, 10, Color.FromArgb(241, 243, 247), Grey);
            g.DrawString($"Table {table}", font, text, top, center);

            for (int chair = 1; chair <= 4; chair++)
            {
                var r = ChairBounds(table, chair);
                seats.TryGetValue((table, chair), out var p);
                var (fill, border) =
                    p is null || !slotValid ? (GreyFill, Grey)
                    : mine.Contains(p.Id) || Selected?.Id == p.Id ? (GreenFill, Green)
                    : taken.Contains(p.Id) ? (GreyFill, Grey)
                    : (FreeFill, Free);
                DrawRounded(g, r, 12, fill, border);
                var mark = p is null || taken.Contains(p.Id) && !mine.Contains(p.Id) ? Icon24.Close
                    : mine.Contains(p.Id) || Selected?.Id == p.Id ? Icon24.Check : Icon24.None;
                if (mark == Icon24.None) g.DrawString(chair.ToString(), font, text, r, center);
                else Icons.Draw(g, mark, RectangleF.Inflate(r, -r.Width * 0.27f, -r.Height * 0.27f), mark == Icon24.Check ? Color.White : Color.FromArgb(150, 156, 168), 2.6f);
            }
        }

        // Légende
        float x = Origin.X, y = walls.Bottom + 18;
        foreach (var (label, fill, border) in new[] { ("Mes places", GreenFill, Green), ("Places libres", FreeFill, Free), ("Occupées", GreyFill, Grey) })
        {
            DrawRounded(g, new RectangleF(x, y, 20, 20), 5, fill, border);
            g.DrawString(label, font, text, x + 26, y + 2);
            x += 160;
        }
    }

    private static void DrawRounded(Graphics g, RectangleF r, float radius, Color fill, Color border) =>
        Theme.FillRounded(g, r, radius, fill, border, 2);
}
