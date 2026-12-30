using BibliothequeITBS.Models;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace BibliothequeITBS.Views;

/// <summary>Carte cliquable d'une réservation.</summary>
public sealed class ReservationCard : Control
{
    private readonly Reservation r;
    private readonly bool showStudent;
    private bool hover;

    public ReservationCard(Reservation reservation, bool showStudentName)
    {
        r = reservation;
        showStudent = showStudentName;
        Size = new Size(320, 174);
        Margin = new Padding(0, 2, 14, 12);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleName = $"Réservation place {r.PlaceNumber}, {r.Date:dd/MM/yyyy}, {r.Status}";
    }

    public static (Color Text, Color Fill) Colors(string status) => status switch
    {
        ReservationStatus.Confirmed => (Color.FromArgb(67, 56, 202), Color.FromArgb(224, 231, 255)),
        ReservationStatus.Present => (Color.FromArgb(21, 128, 61), Color.FromArgb(220, 252, 231)),
        ReservationStatus.Expired => (Color.FromArgb(185, 28, 28), Color.FromArgb(254, 226, 226)),
        ReservationStatus.Cancelled => (Color.FromArgb(146, 64, 14), Color.FromArgb(254, 243, 199)),
        _ => (Color.FromArgb(75, 85, 99), Color.FromArgb(229, 231, 235))
    };

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);
        var (accent, fill) = Colors(r.Status);
        var active = hover || Focused;

        for (int i = 3; i >= 1; i--)          // ombre légère, comme les autres cartes
            Theme.FillRounded(g, new RectangleF(1, 1 + i, Width - 3, Height - 5), 14, Color.FromArgb(7, 30, 27, 75));
        var body = new RectangleF(1, 1, Width - 3, Height - 5);
        Theme.FillRounded(g, body, 14, Color.White, active ? accent : Theme.Line, active ? 1.8f : 1f);
        Theme.IconTile(g, new RectangleF(16, 16, 44, 44), Icon24.Seat, accent);

        using var big = new Font("Segoe UI", 17, FontStyle.Bold);
        using var bold = new Font("Segoe UI", 10, FontStyle.Bold);
        using var small = new Font("Segoe UI", 9);
        var navy = Theme.Navy;
        var grey = Theme.Muted;

        TextRenderer.DrawText(g, r.PlaceNumber, big, new Point(66, 10), navy);
        var pill = new Rectangle(Width - 112, 18, 94, 26);
        Theme.FillRounded(g, pill, 13, fill);
        TextRenderer.DrawText(g, r.Status, small, pill, accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, showStudent ? $"{r.ZoneName} · {r.StudentName}" : r.ZoneName, small,
            new Rectangle(69, 43, Width - 85, 20), grey, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        Icons.Draw(g, Icon24.Calendar, new RectangleF(18, 80, 18, 18), grey);
        TextRenderer.DrawText(g, r.Date.ToString("dddd d MMMM", new System.Globalization.CultureInfo("fr-FR")), bold, new Point(42, 79), navy);
        Icons.Draw(g, Icon24.Clock, new RectangleF(18, 106, 18, 18), grey);
        TextRenderer.DrawText(g, $"{r.Start} – {r.End}", bold, new Point(42, 105), navy);
        TextRenderer.DrawText(g, "Voir les détails", small, new Point(15, 137), accent);
        Icons.Draw(g, Icon24.Right, new RectangleF(Width - 34, 139, 15, 15), accent);
    }
}
