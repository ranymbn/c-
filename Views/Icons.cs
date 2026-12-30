using System.Drawing.Drawing2D;

namespace BibliothequeITBS.Views;

/// <summary>Icônes de l'application.</summary>
internal enum Icon24
{
    None, Home, Book, Loans, Calendar, Tag, Pin, Qr, Bell, Logout, Plus, Close, Left, Right, Refresh,
    Search, Check, Alert, Info, Question, User, Lock, Clock, Enter, Exit, Seat, List, Edit, Send
}

/// <summary>Icônes dessinées en vectoriel : elles s'affichent partout de la même façon, sans police spéciale.</summary>
internal static class Icons
{
    /// <summary>Dessine l'icône (grille de 24 × 24) dans le rectangle donné.</summary>
    public static void Draw(Graphics g, Icon24 icon, RectangleF r, Color color, float width = 2f)
    {
        if (icon == Icon24.None) return;
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 24f, r.Height / 24f);
        using var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(color);

        void L(params float[] p)
        {
            var points = new PointF[p.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new PointF(p[2 * i], p[2 * i + 1]);
            g.DrawLines(pen, points);
        }
        void Dot(float x, float y, float radius = 1.3f) => g.FillEllipse(brush, x - radius, y - radius, 2 * radius, 2 * radius);
        void Circle(float x, float y, float radius) => g.DrawEllipse(pen, x - radius, y - radius, 2 * radius, 2 * radius);
        void Box(float x, float y, float w, float h, float radius)
        {
            using var path = Theme.Rounded(new RectangleF(x, y, w, h), radius);
            g.DrawPath(pen, path);
        }

        switch (icon)
        {
            case Icon24.Home: L(3, 11, 12, 3, 21, 11); L(5.5f, 9.5f, 5.5f, 20, 18.5f, 20, 18.5f, 9.5f); L(10, 20, 10, 14, 14, 14, 14, 20); break;
            case Icon24.Book: L(12, 6.5f, 8.5f, 4.5f, 3, 4.5f, 3, 18, 8.5f, 18, 12, 20, 15.5f, 18, 21, 18, 21, 4.5f, 15.5f, 4.5f, 12, 6.5f, 12, 20); break;
            case Icon24.Loans: L(4, 8, 20, 8); L(16, 4, 20, 8, 16, 12); L(20, 16, 4, 16); L(8, 12, 4, 16, 8, 20); break;
            case Icon24.Calendar: Box(3.5f, 5, 17, 15.5f, 2.5f); L(3.5f, 10, 20.5f, 10); L(8, 3, 8, 6.5f); L(16, 3, 16, 6.5f); Dot(8.5f, 14.5f); Dot(12, 14.5f); Dot(15.5f, 14.5f); break;
            case Icon24.Tag: L(12.5f, 3.5f, 20.5f, 3.5f, 20.5f, 11.5f, 11.5f, 20.5f, 3.5f, 12.5f, 12.5f, 3.5f); Dot(16.5f, 7.5f, 1.5f); break;
            case Icon24.Pin: g.DrawBezier(pen, 12, 21, 3, 13, 5, 3, 12, 3); g.DrawBezier(pen, 12, 21, 21, 13, 19, 3, 12, 3); Circle(12, 9.5f, 2.3f); break;
            case Icon24.Qr: Box(3.5f, 3.5f, 6.5f, 6.5f, 1); Box(14, 3.5f, 6.5f, 6.5f, 1); Box(3.5f, 14, 6.5f, 6.5f, 1); L(14, 14, 14, 17); L(17.5f, 14, 20.5f, 14); L(20.5f, 17.5f, 20.5f, 20.5f, 17, 20.5f); Dot(14, 20.5f, 1); Dot(17.3f, 17.3f, 1); break;
            case Icon24.Bell: g.DrawBezier(pen, 6, 16.5f, 6, 7, 7, 4, 12, 4); g.DrawBezier(pen, 18, 16.5f, 18, 7, 17, 4, 12, 4); L(4, 16.8f, 20, 16.8f); L(12, 2.5f, 12, 4); g.DrawArc(pen, 9.7f, 17.5f, 4.6f, 4, 10, 160); break;
            case Icon24.Logout: L(10, 4, 4.5f, 4, 4.5f, 20, 10, 20); L(9.5f, 12, 20, 12); L(16, 8, 20, 12, 16, 16); break;
            case Icon24.Plus: L(12, 5, 12, 19); L(5, 12, 19, 12); break;
            case Icon24.Close: L(6, 6, 18, 18); L(18, 6, 6, 18); break;
            case Icon24.Left: L(14.5f, 5.5f, 8, 12, 14.5f, 18.5f); break;
            case Icon24.Right: L(9.5f, 5.5f, 16, 12, 9.5f, 18.5f); break;
            case Icon24.Refresh: g.DrawArc(pen, 4.5f, 4.5f, 15, 15, -30, -290); L(19.5f, 4, 19, 8.8f, 14.5f, 7.8f); break;
            case Icon24.Search: Circle(10.5f, 10.5f, 6.5f); L(15.5f, 15.5f, 20.5f, 20.5f); break;
            case Icon24.Check: L(5, 12.5f, 10, 17.5f, 19, 7); break;
            case Icon24.Alert: L(12, 3.5f, 21.5f, 20, 2.5f, 20, 12, 3.5f, 21.5f, 20); L(12, 10, 12, 14); Dot(12, 17); break;
            case Icon24.Info: Circle(12, 12, 9); L(12, 11.5f, 12, 16.5f); Dot(12, 7.8f); break;
            case Icon24.Question: Circle(12, 12, 9); g.DrawArc(pen, 9.2f, 6.8f, 5.6f, 5.6f, 180, 230); L(12.8f, 12.2f, 12, 13.8f); Dot(12, 17); break;
            case Icon24.User: Circle(12, 8, 4); g.DrawArc(pen, 4.5f, 14.5f, 15, 14, 185, 170); break;
            case Icon24.Lock: Box(5, 10.5f, 14, 10, 2.5f); g.DrawArc(pen, 8, 3.5f, 8, 9, 180, 180); L(8, 8, 8, 10); L(16, 8, 16, 10); Dot(12, 15.5f, 1.5f); break;
            case Icon24.Clock: Circle(12, 12, 9); L(12, 7, 12, 12.3f, 15.5f, 14); break;
            case Icon24.Enter: L(14, 4, 19.5f, 4, 19.5f, 20, 14, 20); L(4, 12, 14, 12); L(10, 8, 14, 12, 10, 16); break;
            case Icon24.Exit: L(10, 4, 4.5f, 4, 4.5f, 20, 10, 20); L(10, 12, 20, 12); L(16, 8, 20, 12, 16, 16); break;
            case Icon24.Seat: L(6.5f, 3, 6.5f, 21); L(6.5f, 13, 17.5f, 13, 17.5f, 21); break;
            case Icon24.List: L(9, 6, 20, 6); L(9, 12, 20, 12); L(9, 18, 20, 18); Dot(4.5f, 6); Dot(4.5f, 12); Dot(4.5f, 18); break;
            case Icon24.Edit: L(4, 20, 5, 15.5f, 16, 4.5f, 19.5f, 8, 8.5f, 19, 4, 20); break;
            case Icon24.Send: L(20.5f, 3.5f, 3.5f, 10, 10.5f, 13.5f, 14, 20.5f, 20.5f, 3.5f, 10.5f, 13.5f); break;
        }
        g.Restore(state);
    }
}
