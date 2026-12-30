using BibliothequeITBS.Controllers;
using BibliothequeITBS.Models;
using QRCoder;
using System.Data;
using System.Drawing;
using System.Globalization;

namespace BibliothequeITBS.Views;

public sealed partial class MainView : Form
{
    private readonly AppUser user;
    private readonly DashboardController dashboard = new();
    private readonly CatalogueController catalogue = new();
    private readonly LoanController loans = new();
    private readonly ReservationController reservations = new();
    private readonly SpaceController spaces = new();
    private readonly NotificationController notifications = new();
    private readonly AccessController access = new();
    private readonly Panel content = new();
    private readonly Label pageTitle = new();
    private readonly Color navy = Color.FromArgb(24, 23, 54);
    private readonly Color blue = Color.FromArgb(79, 70, 229);
    private readonly Color bg = Color.FromArgb(245, 247, 251);
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 60000 };
    public bool LoggedOut { get; private set; }

    public MainView(AppUser currentUser)
    {
        user = currentUser;
        Text = "Bibliothèque ITBS";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1100, 700);
        BackColor = bg; Font = new Font("Segoe UI", 9);
        BuildShell();
        RunAutomaticRules();
        timer.Tick += (_, _) => { RunAutomaticRules(); ShowAlerts(); };
        Shown += (_, _) => ShowAlerts();
        timer.Start();
        FormClosed += (_, _) => { timer.Stop(); timer.Dispose(); };
        ShowDashboard();
    }

    // Règles automatiques : chaque contrôleur applique les siennes
    private void RunAutomaticRules()
    {
        loans.RunAutomaticRules();
        reservations.RunAutomaticRules();
    }

    private void ShowAlerts()
    {
        var alerts = notifications.TakeAlerts(user);
        if (alerts.Count > 0)
            MessageView.Warn(string.Join("\n\n", alerts), "Attention");
    }

    // ---------- Structure générale ----------

    private void BuildShell()
    {
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 244, BackColor = navy };
        sidebar.Paint += (_, e) =>
        {
            Theme.FillGradient(e.Graphics, new RectangleF(20, 20, 44, 44), 12, blue, Theme.Violet);
            Icons.Draw(e.Graphics, Icon24.Book, new RectangleF(31, 31, 22, 22), Color.White);
            Theme.FillRounded(e.Graphics, new RectangleF(14, 86, 215, 68), 12, Theme.Mix(navy, Color.White, 0.07f));
            Theme.FillGradient(e.Graphics, new RectangleF(26, 100, 40, 40), 20, Theme.Violet, blue);
            using var bold = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, Initials(user.Nom), bold, new Rectangle(26, 100, 40, 40), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        };
        Label SideLabel(string text, float size, bool bold, Color color, Rectangle bounds) => new()
        {
            Text = text, Bounds = bounds, AutoEllipsis = true, UseMnemonic = false, ForeColor = color, BackColor = bounds.Y > 80 ? Theme.Mix(navy, Color.White, 0.07f) : navy,
            TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
        };
        var pale = Color.FromArgb(165, 170, 205);
        sidebar.Controls.AddRange(new Control[]
        {
            SideLabel("Bibliothèque", 12.5f, true, Color.White, new Rectangle(74, 18, 160, 26)),
            SideLabel("IT Business School", 8.5f, false, pale, new Rectangle(75, 44, 160, 18)),
            SideLabel(user.Nom, 9.5f, true, Color.White, new Rectangle(76, 98, 146, 22)),
            SideLabel(user.RoleLabel, 8.5f, false, pale, new Rectangle(76, 120, 146, 20))
        });

        int y = 176;
        void Nav(string text, Icon24 icon, Action action) { AddNav(sidebar, text, icon, y, action); y += 48; }
        Nav("Tableau de bord", Icon24.Home, ShowDashboard);
        Nav("Catalogue des livres", Icon24.Book, ShowCatalogue);
        Nav("Emprunts", Icon24.Loans, ShowLoans);
        Nav("Réservations", Icon24.Calendar, ShowReservations);
        if (user.IsLibrarian)
        {
            Nav("Catégories", Icon24.Tag, ShowCategories);
            Nav("Zones & places", Icon24.Pin, ShowSpaces);
            Nav("Accès & QR Code", Icon24.Qr, ShowAccess);
        }
        Nav("Notifications", Icon24.Bell, ShowNotifications);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = navy };
        var logout = new ModernButton { Text = "Déconnexion", Icon = Icon24.Logout, Bounds = new Rectangle(14, 6, 215, 42), ForeColor = Color.FromArgb(252, 165, 165), BackColor = navy, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0) };
        logout.Click += (_, _) =>
        {
            if (Confirm("Voulez-vous vraiment vous déconnecter ?")) { LoggedOut = true; Close(); }
        };
        bottom.Controls.Add(logout);
        sidebar.Controls.Add(bottom);

        // barre du haut : titre à gauche, date alignée à droite quelle que soit la taille de la fenêtre
        var top = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.White };
        top.Paint += (_, e) => { using var pen = new Pen(Theme.Line); e.Graphics.DrawLine(pen, 0, top.Height - 1, top.Width, top.Height - 1); };
        pageTitle.AutoSize = false;
        pageTitle.UseMnemonic = false;
        pageTitle.SetBounds(28, 0, 560, 76);
        pageTitle.TextAlign = ContentAlignment.MiddleLeft;
        pageTitle.Font = new Font("Segoe UI", 19, FontStyle.Bold);
        pageTitle.ForeColor = navy;
        var date = new Label { Text = DateTime.Now.ToString("dddd d MMMM yyyy", new CultureInfo("fr-FR")), AutoSize = true, ForeColor = Theme.Muted, Font = new Font("Segoe UI", 10) };
        int unread = 0;
        var bell = new ModernButton { Size = new Size(46, 44), BackColor = Color.White, ForeColor = navy, Icon = Icon24.Bell, AccessibleName = "Notifications" };
        bell.PaintExtra = g =>
        {
            if (unread == 0) return;
            var dot = new Rectangle(24, 3, 19, 19);
            Theme.FillRounded(g, dot, 9, Color.Crimson, Color.White, 1.5f);
            using var small = new Font("Segoe UI", 7f, FontStyle.Bold);
            TextRenderer.DrawText(g, unread > 9 ? "9+" : unread.ToString(), small, dot, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        };
        void PlaceRight()
        {
            bell.Location = new Point(Math.Max(0, top.ClientSize.Width - bell.Width - 28), (top.Height - bell.Height) / 2);
            date.Location = new Point(bell.Left - date.Width - 18, (top.Height - date.Height) / 2);
        }
        void CountUnread() { unread = notifications.UnreadCount(user); bell.Invalidate(); }
        bell.Click += (_, _) => { Activate("Notifications"); ShowNotifications(); };
        var refresh = new System.Windows.Forms.Timer { Interval = 3000, Enabled = true };
        refresh.Tick += (_, _) => CountUnread();
        Shown += (_, _) => { PlaceRight(); CountUnread(); };
        FormClosed += (_, _) => refresh.Dispose();
        top.Resize += (_, _) => PlaceRight();
        top.Controls.AddRange(new Control[] { bell, date, pageTitle });
        PlaceRight();

        content.Dock = DockStyle.Fill; content.Padding = new Padding(26, 20, 26, 22); content.BackColor = bg;
        Controls.Add(content); Controls.Add(top); Controls.Add(sidebar);
    }

    private static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0])));

    private readonly Dictionary<string, ModernButton> navigation = new();

    private void AddNav(Control parent, string text, Icon24 icon, int y, Action action)
    {
        var b = new ModernButton { Text = text, Icon = icon, Location = new Point(14, y), Size = new Size(215, 42), BackColor = navy, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0) };
        navigation[text] = b;
        if (navigation.Count == 1) Activate(text);   // le tableau de bord est affiché au démarrage
        else b.ForeColor = Color.FromArgb(196, 200, 226);
        b.Click += (_, _) => { Activate(text); action(); };
        parent.Controls.Add(b);
    }

    /// <summary>Met en évidence la rubrique ouverte dans le menu.</summary>
    private void Activate(string page)
    {
        foreach (var (name, b) in navigation)
        {
            b.BackColor = name == page ? blue : navy;
            b.ForeColor = name == page ? Color.White : Color.FromArgb(196, 200, 226);
        }
    }

    private void SetPage(string title)
    {
        content.Controls.Clear(); pageTitle.Text = title;
    }

    // ---------- Tableau de bord ----------

    private void ShowDashboard()
    {
        SetPage("Tableau de bord");
        var page = new Panel { Dock = DockStyle.Fill, BackColor = bg, AutoScroll = true };
        var hello = DateTime.Now.Hour < 12 ? "Bonjour" : DateTime.Now.Hour < 18 ? "Bon après-midi" : "Bonsoir";

        var banner = new CardPanel { Height = 140 };
        banner.Decor = g =>
        {
            var area = new RectangleF(1, 1, banner.Width - 3, banner.Height - 5);
            Theme.FillGradient(g, area, 14, blue, Theme.Violet, 15f);
            using var shape = Theme.Rounded(area, 14);
            g.SetClip(shape);
            using var soft = new SolidBrush(Color.FromArgb(26, Color.White));
            g.FillEllipse(soft, banner.Width - 210, -70, 230, 230);
            g.FillEllipse(soft, banner.Width - 340, 60, 170, 170);
            g.ResetClip();
            Icons.Draw(g, Icon24.Book, new RectangleF(banner.Width - 128, 36, 66, 66), Color.FromArgb(225, 255, 255, 255), 1.5f);
            using var big = new Font("Segoe UI", 20, FontStyle.Bold);
            using var normal = new Font("Segoe UI", 10.5f);
            TextRenderer.DrawText(g, $"{hello}, {user.Nom}", big, new Rectangle(26, 28, banner.Width - 230, 44), Color.White, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Voici un aperçu de l'activité de la bibliothèque.", normal, new Point(29, 80), Color.FromArgb(232, 232, 255));
        };
        page.Controls.Add(banner);

        Icon24[] icons = { Icon24.Book, Icon24.Loans, Icon24.Calendar, Icon24.User };
        var cards = dashboard.GetStatistics(user).Select((item, i) => StatCard(item.Key, item.Value, icons[i % icons.Length], Theme.Accents[i % Theme.Accents.Length])).ToList();
        cards.ForEach(page.Controls.Add);

        var loanList = ListCard(user.IsLibrarian ? "Emprunts à suivre" : "Mes emprunts en cours", Icon24.Loans, "Aucun emprunt en cours.",
            user.IsLibrarian ? "Traiter les emprunts" : "Mes emprunts", () => { Activate("Emprunts"); ShowLoans(); },
            loans.GetLoans(user).Where(l => LoanStatus.IsActive(l.Status)).OrderBy(l => l.DueDate).Take(3)
                 .Select(l => (l.BookTitle, (user.IsLibrarian ? l.StudentName + " · " : "") + $"retour le {l.DueDate:dd/MM/yyyy}", l.Status)));
        var seatList = ListCard(user.IsLibrarian ? "Réservations à venir" : "Mes prochaines réservations", Icon24.Seat, "Aucune réservation à venir.",
            user.IsLibrarian ? "Voir les réservations" : "Mes réservations", () => { Activate("Réservations"); ShowReservations(); },
            reservations.GetReservations(user).Where(r => r.Status is ReservationStatus.Confirmed or ReservationStatus.Present or ReservationStatus.Pending)
                 .OrderBy(r => r.StartsAt).Take(3)
                 .Select(r => ($"Place {r.PlaceNumber}", (user.IsLibrarian ? r.StudentName + " · " : "") + $"{r.Date:dd/MM/yyyy}, {r.Start} – {r.End}", r.Status)));
        page.Controls.Add(loanList); page.Controls.Add(seatList);

        // Les cartes se partagent toute la largeur de la fenêtre
        void Arrange()
        {
            const int gap = 16;
            int w = page.ClientSize.Width - 4, x0 = page.AutoScrollPosition.X, y0 = page.AutoScrollPosition.Y;
            if (w < 300) return;
            banner.SetBounds(x0, y0, w, 140);
            int card = (w - 3 * gap) / 4;
            for (int i = 0; i < cards.Count; i++) cards[i].SetBounds(x0 + i * (card + gap), y0 + 156, card, 118);
            int half = (w - gap) / 2;
            loanList.SetBounds(x0, y0 + 290, half, 304);
            seatList.SetBounds(x0 + half + gap, y0 + 290, half, 304);
        }
        page.Resize += (_, _) => Arrange();
        content.Controls.Add(page);
        Arrange();
    }

    private CardPanel StatCard(string label, long value, Icon24 icon, Color accent)
    {
        var card = new CardPanel { Accent = accent };
        card.Decor = g =>
        {
            Theme.IconTile(g, new RectangleF(18, 30, 52, 52), icon, accent);
            using var big = new Font("Segoe UI", 21, FontStyle.Bold);
            using var small = new Font("Segoe UI", 9);
            TextRenderer.DrawText(g, value.ToString(), big, new Point(80, 22), navy);
            TextRenderer.DrawText(g, label, small, new Rectangle(83, 66, card.Width - 90, 36), Theme.Muted, TextFormatFlags.WordBreak);
        };
        return card;
    }

    /// <summary>Carte du tableau de bord : quelques lignes récentes et un bouton pour ouvrir l'écran complet.</summary>
    private CardPanel ListCard(string title, Icon24 icon, string emptyText, string buttonText, Action open, IEnumerable<(string Title, string Detail, string State)> items)
    {
        var rows = items.ToList();
        var card = new CardPanel();
        card.Decor = g =>
        {
            using var head = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            using var bold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var small = new Font("Segoe UI", 8.5f);
            using var pen = new Pen(Color.FromArgb(238, 240, 246));
            const TextFormatFlags cut = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, title, head, new Rectangle(18, 16, card.Width - 36, 28), navy, cut);
            if (rows.Count == 0)
            {
                Theme.IconTile(g, new RectangleF(card.Width / 2f - 26, 88, 52, 52), icon, blue);
                TextRenderer.DrawText(g, emptyText, bold, new Rectangle(10, 150, card.Width - 20, 26), Theme.Muted, TextFormatFlags.HorizontalCenter);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                int y = 54 + i * 60;
                g.DrawLine(pen, 20, y, card.Width - 22, y);
                Theme.IconTile(g, new RectangleF(20, y + 11, 38, 38), icon, blue);
                TextRenderer.DrawText(g, rows[i].Title, bold, new Rectangle(66, y + 10, card.Width - 190, 22), navy, cut);
                TextRenderer.DrawText(g, rows[i].Detail, small, new Rectangle(66, y + 32, card.Width - 190, 20), Theme.Muted, cut);
                var (fore, fill) = Theme.StateColors(rows[i].State);
                var pill = new Rectangle(card.Width - 116, y + 18, 94, 25);
                Theme.FillRounded(g, pill, 12, fill);
                TextRenderer.DrawText(g, rows[i].State, small, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        };
        var button = MiniButton(buttonText, 18, 248, 200, open, true, 38);
        button.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        card.Size = new Size(400, 304);
        card.Controls.Add(button);
        return card;
    }

    // ---------- Catalogue ----------

    private void ShowCatalogue()
    {
        SetPage("Catalogue des livres");
        const int pageSize = 12;
        int page = 1;
        var search = new TextBox { PlaceholderText = "Rechercher : titre, auteur, ISBN, mot-clé…", Width = 300, Font = new Font("Segoe UI", 10) };
        search.Width = 285;
        var cats = catalogue.GetCategories();
        cats.Insert(0, new Category { Id = 0, Name = "Toutes les catégories" });
        var cat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190, Font = new Font("Segoe UI", 10), DataSource = cats, DisplayMember = "Name", ValueMember = "Id" };
        var onlyAvail = new CheckBox { Text = "Disponibles uniquement", AutoSize = false, Size = new Size(172, 32), TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5f) };
        var pageLabel = new Label { AutoSize = true, Margin = new Padding(12, 9, 0, 0), ForeColor = Color.FromArgb(90, 105, 125), Font = new Font("Segoe UI", 9.5f) };

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = bg, Padding = new Padding(0, 4, 0, 0) };
        var bar = Toolbar(search, cat, onlyAvail);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, BackColor = bg, Padding = new Padding(2, 10, 0, 0) };
        ModernButton btnPrev = null!, btnNext = null!;

        // Autant de colonnes que possible, les cartes remplissent la largeur
        int CardWidth()
        {
            int w = flow.ClientSize.Width - (flow.VerticalScroll.Visible ? 2 : SystemInformation.VerticalScrollBarWidth + 2);
            int columns = Math.Max(1, w / 312);
            return Math.Max(298, w / columns - 14);
        }

        Panel BuildCard(Book b)
        {
            var id = b.Id;
            var title = b.Title;
            var category = b.CategoryName;
            var total = b.Copies;
            var free = b.AvailableCopies;
            var withdrawn = b.IsWithdrawn;
            DateTime? back = b.NextReturn;

            var (text, colors) = withdrawn
                ? ("Retiré du prêt", Theme.Neutral)
                : free > 0
                    ? ($"Disponible  ·  {free} sur {total}", Theme.Good)
                    : (back is null ? "Indisponible" : $"Indisponible  ·  retour le {back:dd/MM}", Theme.Bad);

            var accent = Theme.Accents[category.Sum(ch => (int)ch) % Theme.Accents.Length];
            var card = new CardPanel { Size = new Size(CardWidth(), user.IsLibrarian ? 230 : 190), Margin = new Padding(0, 6, 14, 8), Cursor = Cursors.Hand, Clickable = true, Accent = accent };
            card.Decor = g =>           // couverture du livre
            {
                Theme.FillGradient(g, new RectangleF(18, 18, 70, 92), 8, accent, Theme.Mix(accent, navy, 0.45f), 60f);
                using var spine = new Pen(Color.FromArgb(70, Color.White), 2);
                g.DrawLine(spine, 27, 20, 27, 108);
                Icons.Draw(g, Icon24.Book, new RectangleF(42, 48, 32, 32), Color.White, 1.8f);
            };
            const AnchorStyles wide = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            int room = card.Width - 100 - 18;
            var cap = new Label { Text = category.ToUpper(), UseMnemonic = false, AutoEllipsis = true, Bounds = new Rectangle(98, 15, room, 18), Anchor = wide, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), ForeColor = accent };
            var ttl = new Label { Text = title, UseMnemonic = false, Bounds = new Rectangle(97, 33, room, 44), Anchor = wide, AutoEllipsis = true, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = navy };
            var by = new Label { Text = "par " + b.Author, UseMnemonic = false, Bounds = new Rectangle(98, 78, room, 20), Anchor = wide, AutoEllipsis = true, ForeColor = Theme.Muted };
            var badge = new Pill { Text = text, Bounds = new Rectangle(18, 115, card.Width - 38, 26), Anchor = wide };
            badge.SetColors(colors);
            card.Controls.AddRange(new Control[] { cap, ttl, by, badge });

            card.Controls.Add(MiniButton("Fiche", 18, 148, 70, () => ShowBookDetail(id, Reload)));
            if (user.IsLibrarian)
            {
                card.Controls.Add(MiniButton("Modifier", 94, 148, 84, () => EditBook(id, Reload)));
                card.Controls.Add(MiniButton("Supprimer", 184, 148, 92, () => RunSafe(() =>
                {
                    if (Confirm($"Supprimer « {title} » du catalogue ?")) { catalogue.DeleteBook(id); Reload(); }
                })));
                card.Controls.Add(MiniButton(withdrawn ? "Remettre au prêt" : "Retirer du prêt", 18, 187, 258, () => RunSafe(() =>
                {
                    if (!withdrawn && !Confirm($"Retirer « {title} » du prêt ?")) return;
                    catalogue.SetBookActive(id, withdrawn); Reload();
                })));
            }
            else
            {
                var suggested = b.SuggestedPickupDate();
                var borrow = MiniButton(free > 0 ? "Emprunter" : "Emprunter plus tard", 94, 148, card.Width - 114, () => RequestLoan(Reload, id, suggested), true);
                borrow.Anchor = wide;
                borrow.Enabled = !withdrawn;
                card.Controls.Add(borrow);
            }

            foreach (Control c in new Control[] { card, cap, ttl, by, badge })
            { c.Cursor = Cursors.Hand; c.Click += (_, _) => ShowBookDetail(id, Reload); }
            return card;
        }

        void Reload()
        {
            var kw = search.Text.Trim();
            var cid = cat.SelectedValue is null ? 0 : Convert.ToInt64(cat.SelectedValue);
            var total = catalogue.CountBooks(kw, cid, onlyAvail.Checked);
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Min(Math.Max(page, 1), pages);
            var found = catalogue.GetBooks(kw, cid, page, pageSize, onlyAvail.Checked);

            flow.SuspendLayout();
            while (flow.Controls.Count > 0) flow.Controls[0].Dispose();

            string? last = null; Control? previous = null;
            foreach (var b in found)
            {
                if (b.CategoryName != last)               // en-tête de catégorie sur sa propre ligne
                {
                    if (previous is not null) flow.SetFlowBreak(previous, true);
                    var h = new Label
                    {
                        Text = b.CategoryName.ToUpper(),
                        Tag = "header",
                        AutoSize = false,
                        Size = new Size(Math.Max(400, flow.ClientSize.Width - 30), 34),
                        TextAlign = ContentAlignment.BottomLeft,
                        Font = new Font("Segoe UI", 10, FontStyle.Bold),
                        ForeColor = blue,
                        Margin = new Padding(0, 8, 0, 0)
                    };
                    flow.Controls.Add(h); flow.SetFlowBreak(h, true);
                    previous = null; last = b.CategoryName;
                }
                var card = BuildCard(b);
                flow.Controls.Add(card); previous = card;
            }
            if (found.Count == 0)
                flow.Controls.Add(new Label
                {
                    Text = "Aucun livre trouvé.\nEssayez un autre mot-clé, ou cliquez sur « Effacer » pour revoir tout le catalogue.",
                    AutoSize = true,
                    Margin = new Padding(12),
                    ForeColor = Theme.Muted,
                    Font = new Font("Segoe UI", 10.5f)
                });
            flow.ResumeLayout();

            btnPrev.Enabled = page > 1; btnNext.Enabled = page < pages;
            pageLabel.Text = $"Page {page} / {pages}   ·   {total} livre(s)";
        }
        void NewSearch() { page = 1; Reload(); }

        // recherche automatique 350 ms après la dernière frappe
        var debounce = new System.Windows.Forms.Timer { Interval = 350 };
        debounce.Tick += (_, _) => { debounce.Stop(); NewSearch(); };
        search.TextChanged += (_, _) => { debounce.Stop(); debounce.Start(); };
        search.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; debounce.Stop(); NewSearch(); } };
        cat.SelectedIndexChanged += (_, _) => NewSearch();
        onlyAvail.CheckedChanged += (_, _) => NewSearch();
        flow.Resize += (_, _) =>
        {
            foreach (Control c in flow.Controls)
                c.Width = c.Tag as string == "header" ? Math.Max(400, flow.ClientSize.Width - 30) : c is CardPanel ? CardWidth() : c.Width;
        };

        AddAction(bar, "Effacer", () => { search.Clear(); cat.SelectedIndex = 0; onlyAvail.Checked = false; NewSearch(); });
        if (user.IsLibrarian) AddAction(bar, "Ajouter un livre", () => EditBook(null, Reload), Icon24.Plus, true);
        btnPrev = AddAction(footer, "Précédent", () => { page--; Reload(); }, Icon24.Left);
        btnNext = AddAction(footer, "Suivant", () => { page++; Reload(); }, Icon24.Right);
        btnNext.IconAfter = true;
        footer.Controls.Add(pageLabel);

        content.Controls.Add(flow); content.Controls.Add(footer); content.Controls.Add(bar);
        Reload();
    }

    // ---------- Fiche d'un livre ----------

    private void ShowBookDetail(long id, Action? onChanged = null)
    {
        var book = catalogue.GetBook(id);
        if (book is null) { MessageView.Warn("Ce livre n'existe plus.", "Catalogue"); onChanged?.Invoke(); return; }

        var total = book.Copies;
        var free = book.AvailableCopies;
        var withdrawn = book.IsWithdrawn;
        DateTime? back = book.NextReturn;
        var isbn = book.Isbn;
        var action = "";

        // périodes où tous les exemplaires sont pris (ex. « Complet : du 05/12 au 19/12 »)
        var horizon = DateTime.Today.AddDays(90);
        var full = loans.GetFullPeriods(id);
        var fullText = full.Count == 0 ? "" : "Complet : " + string.Join("  ;  ", full.Take(3).Select(p =>
            p.To >= horizon ? $"à partir du {p.From:dd/MM}"
            : p.From == p.To ? $"le {p.From:dd/MM}"
            : $"du {p.From:dd/MM} au {p.To:dd/MM}"));
        var extra = fullText.Length > 0 ? "\n" + fullText : "";

        using var f = CreateDialog("Fiche du livre", 520, user.IsLibrarian ? 470 : 420);
        f.Controls.Add(new Label { Text = book.CategoryName.ToUpper(), Bounds = new Rectangle(30, 22, 460, 20), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = blue });
        f.Controls.Add(new Label { Text = book.Title, Bounds = new Rectangle(30, 44, 460, 66), Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = navy });

        void Line(string label, string value, int y)
        {
            f.Controls.Add(new Label { Text = label, Bounds = new Rectangle(30, y, 130, 25), ForeColor = Theme.Ink, Font = new Font("Segoe UI", 9, FontStyle.Bold) });
            f.Controls.Add(new Label { Text = value, Bounds = new Rectangle(170, y, 320, 25), ForeColor = Color.FromArgb(45, 58, 76) });
        }
        Line("Auteur", book.Author, 120);
        Line("ISBN", string.IsNullOrWhiteSpace(isbn) ? "—" : isbn, 152);
        Line("Exemplaires", $"{total} au total", 184);

        var (head, detail, colors) = withdrawn
            ? ("Retiré du prêt", "Ce livre est temporairement indisponible à l'emprunt (décision de la bibliothèque).", Theme.Neutral)
            : free > 0
                ? ("Disponible aujourd'hui", $"{free} exemplaire(s) disponible(s) sur {total}." + extra, Theme.Good)
                : ("Indisponible aujourd'hui",
                   (back is null ? "Tous les exemplaires sont pris." : $"Prochain retour prévu le {back:dd/MM/yyyy}.") + extra, Theme.Bad);
        var box = new CardPanel { Bounds = new Rectangle(30, 224, 460, 118), BackColor = colors.Fill };
        box.Controls.Add(new Label { Text = head, Bounds = new Rectangle(18, 12, 420, 26), Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = colors.Text });
        box.Controls.Add(new Label { Text = detail, Bounds = new Rectangle(18, 40, 420, 68), ForeColor = colors.Text });
        f.Controls.Add(box);

        if (user.IsLibrarian)
        {
            var loan = PrimaryButton("Créer un emprunt", 30, 356, 225);
            loan.Click += (_, _) => { action = "loan"; f.Close(); };
            loan.Enabled = !withdrawn;
            var close = MiniButton("Fermer", 265, 404, 225, () => f.Close(), false, 42);
            f.Controls.Add(loan);
            f.Controls.Add(MiniButton("Modifier", 265, 356, 225, () => { action = "edit"; f.Close(); }, false, 42));
            f.Controls.Add(MiniButton(withdrawn ? "Remettre au prêt" : "Retirer du prêt", 30, 404, 225, () => { action = "toggle"; f.Close(); }, false, 42));
            f.Controls.Add(close); f.CancelButton = close;
        }
        else
        {
            var borrow = PrimaryButton(free > 0 ? "Emprunter ce livre" : "Emprunter à une autre date", 30, 356, 300);
            borrow.Enabled = !withdrawn;
            borrow.Click += (_, _) => { action = "loan"; f.Close(); };
            var close = MiniButton("Fermer", 345, 356, 145, () => f.Close(), false, 42);
            f.Controls.Add(borrow); f.Controls.Add(close); f.CancelButton = close;
        }
        f.ShowDialog(this);

        var suggestedDate = book.SuggestedPickupDate();
        switch (action)
        {
            case "loan":
                RequestLoan(() => onChanged?.Invoke(), id, suggestedDate);
                break;
            case "edit":
                EditBook(id, () => onChanged?.Invoke());
                break;
            case "toggle":
                if (!withdrawn && !Confirm($"Retirer « {book.Title} » du prêt ?\nLes emprunts déjà en cours ne sont pas modifiés, mais plus personne ne pourra en demander.")) break;
                if (RunSafe(() => catalogue.SetBookActive(id, withdrawn)))
                {
                    onChanged?.Invoke();
                    ShowBookDetail(id, onChanged);      // réaffiche la fiche mise à jour
                }
                break;
        }
    }

    // ---------- Ajout / modification d'un livre ----------

    private void EditBook(long? id, Action onSaved)
    {
        var categories = catalogue.GetCategories();
        if (categories.Count == 0) { MessageView.Warn("Ajoutez d'abord une catégorie (menu « Catégories »).", "Catalogue"); return; }

        Book? book = null; int borrowed = 0;
        if (id.HasValue)
        {
            book = catalogue.GetBook(id.Value);
            if (book is null) { MessageView.Warn("Ce livre n'existe plus.", "Catalogue"); onSaved(); return; }
            borrowed = book.ActiveLoans;
        }

        using var f = CreateDialog(id.HasValue ? "Modifier un livre" : "Ajouter un livre", 500, 520);
        f.Controls.Add(new Label { Text = id.HasValue ? "Modifier le livre" : "Nouveau livre", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = navy, Bounds = new Rectangle(40, 18, 420, 34) });

        var title = AddField(f, "Titre *", 40, 70);
        var author = AddField(f, "Auteur *", 40, 125);
        var isbn = AddField(f, "ISBN", 40, 180);
        title.MaxLength = 200; author.MaxLength = 120; isbn.MaxLength = 20;

        f.Controls.Add(new Label { Text = "Catégorie *", Bounds = new Rectangle(40, 246, 140, 25), ForeColor = Theme.Ink });
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), DataSource = categories, DisplayMember = "Name", ValueMember = "Id" };
        f.Controls.Add(new InputFrame(combo, new Rectangle(190, 238, 260, 38)));

        f.Controls.Add(new Label { Text = "Exemplaires *", Bounds = new Rectangle(40, 301, 140, 25), ForeColor = Theme.Ink });
        var copies = new NumericUpDown { Font = new Font("Segoe UI", 10), Minimum = Math.Max(1, borrowed), Maximum = 999, Value = Math.Max(1, borrowed) };
        f.Controls.Add(new InputFrame(copies, new Rectangle(190, 293, 110, 38)));
        f.Controls.Add(new Label { Text = "nombre total possédé", Bounds = new Rectangle(310, 301, 150, 25), ForeColor = Theme.Muted });

        f.Controls.Add(new Label { Text = "Disponibilité", Bounds = new Rectangle(40, 350, 140, 25), ForeColor = Theme.Ink });
        var active = new CheckBox { Text = "Disponible à l'emprunt", Checked = true, Bounds = new Rectangle(190, 346, 250, 28), Font = new Font("Segoe UI", 10) };
        f.Controls.Add(active);
        var info = new Label { Bounds = new Rectangle(190, 378, 280, 50), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        f.Controls.Add(info);

        void UpdateInfo()
        {
            var t = (int)copies.Value;
            if (!active.Checked) { info.Text = "Le livre restera dans le catalogue mais ne pourra pas être emprunté."; info.ForeColor = Color.FromArgb(75, 85, 99); return; }
            info.ForeColor = Color.FromArgb(22, 101, 52);
            info.Text = id.HasValue
                ? $"{borrowed} exemplaire(s) actuellement emprunté(s) ou réservé(s)\n→ {Math.Max(0, t - borrowed)} disponible(s) sur {t}"
                : $"Les {t} exemplaire(s) seront disponibles dès l'enregistrement.";
        }
        copies.ValueChanged += (_, _) => UpdateInfo();
        active.CheckedChanged += (_, _) => UpdateInfo();

        if (book is not null)
        {
            title.Text = book.Title; author.Text = book.Author; isbn.Text = book.Isbn;
            copies.Value = Math.Clamp(book.Copies, (int)copies.Minimum, (int)copies.Maximum);
            active.Checked = book.IsActive;
        }
        UpdateInfo();

        var cancel = MiniButton("Annuler", 40, 445, 130, () => f.Close(), false, 42);
        var save = PrimaryButton("Enregistrer", 190, 445, 260);
        save.Click += (_, _) =>
        {
            save.Enabled = false;
            var ok = RunSafe(() => catalogue.SaveBook(new Book        // la vue instancie le modèle
            {
                Id = id ?? 0,
                Title = title.Text,
                Author = author.Text,
                Isbn = isbn.Text,
                Copies = (int)copies.Value,
                CategoryId = Convert.ToInt64(combo.SelectedValue),
                IsActive = active.Checked
            }));
            if (ok) { f.DialogResult = DialogResult.OK; f.Close(); }
            else save.Enabled = true;
        };
        f.Controls.Add(cancel); f.Controls.Add(save);
        f.AcceptButton = save; f.CancelButton = cancel;
        f.Shown += (_, _) =>
        {
            if (book is not null)
            {
                var i = categories.FindIndex(c => c.Id == book.CategoryId);
                if (i >= 0) combo.SelectedIndex = i;
            }
            title.Focus();
        };
        if (f.ShowDialog(this) == DialogResult.OK) onSaved();
    }

    // ---------- Catégories ----------

    private void ShowCategories()
    {
        SetPage("Catégories de livres");
        var search = new TextBox { PlaceholderText = "Rechercher une catégorie", Width = 240, Font = new Font("Segoe UI", 10) };
        var bar = Toolbar(search);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = bg, Padding = new Padding(0, 8, 0, 0) };
        Panel? selected = null;

        void Select(Panel card)
        {
            if (selected is not null)
            {
                selected.BackColor = Color.White;
                ((Control)selected.Tag!).Visible = false;
            }
            selected = card;
            card.BackColor = Theme.Soft;
            ((Control)card.Tag!).Visible = true;
        }

        Button SmallButton(string text, int x, int w, Action action)
        {
            return MiniButton(text, x, 0, w, action);
        }

        void Reload()
        {
            var table = catalogue.GetCategoriesWithCount();
            var kw = search.Text.Trim();
            flow.SuspendLayout();
            flow.Controls.Clear();
            selected = null;
            int i = 0;

            foreach (var category in table)
            {
                var id = category.Id;
                var name = category.Name;
                var count = category.BookCount;
                if (kw.Length > 0 && !name.Contains(kw, StringComparison.CurrentCultureIgnoreCase)) continue;

                var accent = Theme.Accents[i++ % Theme.Accents.Length];
                var card = new CardPanel { Size = new Size(286, 146), Margin = new Padding(0, 4, 14, 10), Cursor = Cursors.Hand, Clickable = true, Accent = accent };
                card.Decor = g => Theme.IconTile(g, new RectangleF(18, 20, 48, 48), Icon24.Tag, accent, true);
                var title = new Label
                {
                    Text = name,
                    UseMnemonic = false,
                    Bounds = new Rectangle(76, 18, 192, 28),
                    AutoEllipsis = true,
                    Font = new Font("Segoe UI", 13, FontStyle.Bold),
                    ForeColor = navy
                };
                var info = new Label
                {
                    Text = count == 0 ? "Aucun livre" : count == 1 ? "1 livre" : $"{count} livres",
                    Bounds = new Rectangle(77, 47, 190, 22),
                    ForeColor = Color.FromArgb(120, 135, 155),
                    Font = new Font("Segoe UI", 9.5f)
                };
                var actions = new Panel { Bounds = new Rectangle(16, 92, 252, 34), Visible = false };
                actions.Controls.Add(SmallButton("Livres", 0, 68, () => ShowCategoryBooks(id, name)));
                actions.Controls.Add(SmallButton("Renommer", 74, 88, () => RunSafe(() =>
                {
                    var newName = Prompt("Renommer la catégorie", "Nouveau nom", name);
                    if (newName is not null) { catalogue.RenameCategory(new Category { Id = id, Name = newName }); Reload(); }
                })));
                actions.Controls.Add(SmallButton("Supprimer", 168, 84, () => RunSafe(() =>
                {
                    if (Confirm($"Supprimer la catégorie « {name} » ?")) { catalogue.DeleteCategory(id); Reload(); }
                })));

                card.Tag = actions;
                card.Controls.AddRange(new Control[] { title, info, actions });
                foreach (Control c in new Control[] { card, title, info })
                {
                    c.Click += (_, _) => Select(card);
                    c.DoubleClick += (_, _) => ShowCategoryBooks(id, name);
                    c.Cursor = Cursors.Hand;
                }
                flow.Controls.Add(card);
            }

            if (flow.Controls.Count == 0)
                flow.Controls.Add(new Label
                {
                    Text = kw.Length > 0 ? "Aucune catégorie ne correspond à la recherche." : "Aucune catégorie. Cliquez sur « Ajouter une catégorie » pour commencer.",
                    AutoSize = true,
                    ForeColor = Theme.Muted,
                    Margin = new Padding(10),
                    Font = new Font("Segoe UI", 10)
                });
            flow.ResumeLayout();
        }

        search.TextChanged += (_, _) => Reload();
        AddAction(bar, "Ajouter une catégorie", () => RunSafe(() =>
        {
            var name = Prompt("Nouvelle catégorie", "Nom de la catégorie", "");
            if (name is not null) { catalogue.AddCategory(new Category { Name = name }); Reload(); }
        }), Icon24.Plus, true);

        Reload();
        content.Controls.Add(flow); content.Controls.Add(bar);
    }

    private string? Prompt(string title, string label, string initial)
    {
        using var f = CreateDialog(title, 430, 172);
        f.Controls.Add(new Label { Text = label, Bounds = new Rectangle(30, 25, 370, 25) });
        var box = new TextBox { Font = new Font("Segoe UI", 10), Text = initial, MaxLength = 50 };
        var ok = PrimaryButton("Enregistrer", 30, 105, 370);
        ok.Click += (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); };
        f.Controls.AddRange(new Control[] { new InputFrame(box, new Rectangle(30, 52, 370, 40)), ok });
        f.AcceptButton = ok;
        f.Shown += (_, _) => { box.Focus(); box.SelectAll(); };
        return f.ShowDialog(this) == DialogResult.OK ? box.Text : null;
    }

    private void ShowCategoryBooks(long categoryId, string categoryName)
    {
        var books = catalogue.GetBooks("", categoryId, 1, 500);
        using var f = CreateDialog(categoryName, 680, 460);

        var header = new Label
        {
            Text = categoryName,
            Dock = DockStyle.Top,
            Height = 60,
            Padding = new Padding(24, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = navy
        };
        var close = PrimaryButton("Fermer", 0, 0, 100);
        close.Dock = DockStyle.Bottom; close.Height = 46;
        close.Click += (_, _) => f.Close();

        Control body;
        if (books.Count == 0)
            body = new Label
            {
                Text = "Aucun livre dans cette catégorie.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Theme.Muted,
                Font = new Font("Segoe UI", 10)
            };
        else
        {
            var grid = CreateGrid();
            grid.DataBindingComplete += (_, _) =>
            {
                foreach (var (name, weight) in new[] { ("Livre", 170), ("Auteur", 140), ("ISBN", 80), ("Exemplaires", 95), ("Disponibles", 95) })
                    if (grid.Columns[name] is { } column) column.FillWeight = weight;
            };
            grid.DataSource = BooksToTable(books);
            body = grid;
        }

        f.Controls.Add(body);
        f.Controls.Add(close);
        f.Controls.Add(header);
        f.ShowDialog(this);
    }

    // ---------- Emprunts ----------

    private void ShowLoans()
    {
        SetPage(user.IsLibrarian ? "Gestion des emprunts" : "Mes emprunts");
        var grid = CreateGrid();
        var filter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, Font = new Font("Segoe UI", 10) };
        filter.Items.Add("Tous");
        filter.Items.AddRange(LoanStatus.All);
        filter.SelectedIndex = 0;
        var bar = Toolbar(filter);
        string Cell(string col) => grid.CurrentRow?.Cells[col].Value?.ToString() ?? "";

        void Reload()
        {
            var table = LoansToTable(loans.GetLoans(user, filter.SelectedIndex <= 0 ? "" : filter.Text));
            grid.Tag = filter.SelectedIndex > 0 ? "Aucun emprunt avec ce statut."
                : user.IsLibrarian ? "Aucun emprunt pour le moment."
                : "Vous n'avez aucun emprunt. Cliquez sur « Emprunter un livre » ou parcourez le catalogue.";
            grid.DataSource = table;
        }
        filter.SelectedIndexChanged += (_, _) => Reload();

        // Les statuts sont affichés en pastilles de couleur ; la colonne Étudiant est réservée au bibliothécaire
        grid.DataBindingComplete += (_, _) =>
        {
            if (grid.Columns["Étudiant"] is { } student) student.Visible = user.IsLibrarian;
            foreach (var (name, weight) in new[] { ("Livre", 170), ("Durée", 55), ("Remarque", 190) })
                if (grid.Columns[name] is { } column) column.FillWeight = weight;
        };

        AddAction(bar, "Actualiser", Reload, Icon24.Refresh);
        if (!user.IsLibrarian)
        {
            AddAction(bar, "Emprunter un livre", () => RequestLoan(Reload), Icon24.Plus, true);
            AddAction(bar, "Annuler la demande", () => RunSafe(() =>
            {
                var id = RequireId(grid, "une demande");
                if (!Confirm($"Annuler la demande d'emprunt de « {Cell("Livre")} » ?")) return;
                loans.Cancel(id, user); Reload();
            }));
            AddAction(bar, "Récupérer le livre", () => RunSafe(() =>
            {
                var id = RequireId(grid, "une demande");
                if (!Confirm($"Avez-vous bien pris « {Cell("Livre")} » ?")) return;
                loans.SetInProgress(id, user); Reload();
            }));
            AddAction(bar, "Rendre le livre", () => RunSafe(() =>
            {
                var id = RequireId(grid, "un emprunt");
                if (!Confirm($"Avez-vous bien déposé « {Cell("Livre")} » à la bibliothèque ?")) return;
                loans.ReturnBook(id, user); Reload();
            }));
            content.Controls.Add(new Label { Text = "Une demande « En attente » doit être récupérée à la bibliothèque dans les 24 h suivant la date prévue, sinon elle est annulée.", Dock = DockStyle.Bottom, Height = 36, ForeColor = Theme.Muted });
        }
        else
        {
            AddAction(bar, "Nouvel emprunt", () => RequestLoan(Reload), Icon24.Plus, true);
            AddAction(bar, "Accepter / Récupéré", () => RunSafe(() =>
            {
                var id = RequireId(grid, "une demande");
                if (!Confirm($"Confirmer que {Cell("Étudiant")} a récupéré « {Cell("Livre")} » ?")) return;
                loans.SetInProgress(id, user); Reload();
            }));
            AddAction(bar, "Enregistrer le retour", () => RunSafe(() =>
            {
                var id = RequireId(grid, "un emprunt");
                if (!Confirm($"Enregistrer le retour de « {Cell("Livre")} » par {Cell("Étudiant")} ?")) return;
                loans.ReturnBook(id, user); Reload();
            }));
            AddAction(bar, "Annuler la demande", () => RunSafe(() =>
            {
                var id = RequireId(grid, "une demande");
                if (!Confirm($"Annuler la demande de {Cell("Étudiant")} pour « {Cell("Livre")} » ?\nL'étudiant sera prévenu par une notification.")) return;
                loans.Cancel(id, user); Reload();
            }));
        }
        Reload();
        AddGridPage(grid, bar);
    }

    private void RequestLoan(Action onSaved, long? bookId = null, DateTime? suggested = null)
    {
        var books = loans.GetBooksForLoan();
        if (books.Count == 0) { MessageView.Warn("Le catalogue est vide.", "Emprunt"); return; }

        bool staff = user.IsLibrarian;
        int y0 = staff ? 165 : 95;          // position du champ « Livre »
        int shift = staff ? 97 : 0;         // décalage des blocs du bas

        using var f = CreateDialog(staff ? "Nouvel emprunt" : "Emprunter un livre", 500, staff ? 550 : 500);
        f.Controls.Add(new Label { Text = staff ? "Enregistrer un emprunt" : "Emprunter un livre", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = navy, Bounds = new Rectangle(30, 20, 440, 34) });
        f.Controls.Add(new Label { Text = staff ? "Tapez les coordonnées de l'étudiant, puis choisissez le livre et la durée." : "Choisissez le livre, le jour où vous passerez le récupérer et la durée.", ForeColor = Theme.Muted, Bounds = new Rectangle(30, 56, 440, 22) });

        Label Caption(string t, int y) => new() { Text = t, Bounds = new Rectangle(30, y + 6, 140, 25), ForeColor = Theme.Ink, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

        TextBox? who = null; Label? whoInfo = null; CheckBox? handOver = null;
        if (staff)
        {
            who = new TextBox { Font = new Font("Segoe UI", 10), PlaceholderText = "Matricule, identifiant ou e-mail" };
            whoInfo = new Label { Bounds = new Rectangle(180, 135, 290, 22), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            f.Controls.AddRange(new Control[] { Caption("Étudiant", 95), new InputFrame(who, new Rectangle(180, 93, 290, 38), Icon24.User), whoInfo });
        }

        var combo = new ComboBox { Font = new Font("Segoe UI", 10), DataSource = books, DisplayMember = "LoanLabel", ValueMember = "Id", DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 440 };
        var date = new DateTimePicker { Font = new Font("Segoe UI", 10), MinDate = DateTime.Today, Format = DateTimePickerFormat.Long };
        if (suggested is DateTime s && s.Date >= DateTime.Today) date.Value = s.Date;
        var days = new NumericUpDown { Font = new Font("Segoe UI", 10), Minimum = 1, Maximum = 60, Value = 14 };
        var ret = new Label { Bounds = new Rectangle(180, y0 + 155, 315, 24), ForeColor = blue, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        var status = new Pill { Bounds = new Rectangle(30, 290 + shift, 440, 70), Radius = 10, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        var save = PrimaryButton(staff ? "Enregistrer l'emprunt" : "Envoyer la demande", 180, 385 + shift, 290);

        f.Controls.AddRange(new Control[] { Caption("Livre", y0), new InputFrame(combo, new Rectangle(180, y0 - 2, 290, 38), Icon24.Book), Caption("Récupération le", y0 + 55), new InputFrame(date, new Rectangle(180, y0 + 53, 290, 38), Icon24.Calendar), Caption("Durée (jours)", y0 + 110), new InputFrame(days, new Rectangle(180, y0 + 108, 110, 38)), ret, status });
        foreach (var (label, n, x, w) in new[] { ("7 j", 7, 300, 50), ("14 j", 14, 355, 50), ("30 j", 30, 410, 60) })
            f.Controls.Add(MiniButton(label, x, y0 + 112, w, () => days.Value = n));

        if (staff)
        {
            handOver = new CheckBox { Text = "Le livre est remis à l'étudiant maintenant (emprunt immédiat)", Bounds = new Rectangle(30, y0 + 182, 440, 26), Font = new Font("Segoe UI", 9) };
            f.Controls.Add(handOver);
        }
        else
            f.Controls.Add(new Label { Text = "Le livre doit être récupéré au plus tard 24 h après la date choisie, sinon la demande est annulée automatiquement.", ForeColor = Theme.Muted, Bounds = new Rectangle(30, 440, 440, 40) });

        void Check()
        {
            if (combo.SelectedValue is null) return;
            ret.Text = $"Retour prévu le {Loan.ComputeDueDate(date.Value, (int)days.Value):dddd d MMMM yyyy}";
            long studentId = user.Id;

            if (staff)
            {
                var st = loans.FindStudent(who!.Text);
                if (st is null)
                {
                    whoInfo!.Text = who.Text.Trim().Length == 0 ? "" : "Aucun étudiant trouvé";
                    whoInfo.ForeColor = Color.FromArgb(153, 27, 27);
                    status.Text = "Saisissez le matricule, l'identifiant ou l'e-mail d'un étudiant inscrit.";
                    status.Icon = Icon24.Info; status.SetColors(Theme.Neutral);
                    save.Enabled = false;
                    return;
                }
                whoInfo!.Text = $"{st.Nom}  ({st.Matricule})";
                whoInfo.ForeColor = Color.FromArgb(22, 101, 52);
                studentId = st.Id;
            }

            var (ok, msg) = loans.CheckAvailability(studentId, Convert.ToInt64(combo.SelectedValue), date.Value, (int)days.Value);
            status.Text = msg;
            status.Icon = ok ? Icon24.Check : Icon24.Alert;
            status.SetColors(ok ? Theme.Good : Theme.Bad);
            save.Enabled = ok;
        }

        combo.SelectedIndexChanged += (_, _) => Check();
        date.ValueChanged += (_, _) => Check();
        days.ValueChanged += (_, _) => Check();
        if (staff)
        {
            who!.TextChanged += (_, _) => Check();
            handOver!.CheckedChanged += (_, _) =>
            {
                if (handOver.Checked) date.Value = DateTime.Today;   // remis maintenant = récupération aujourd'hui
                date.Enabled = !handOver.Checked;
                Check();
            };
        }

        save.Click += (_, _) =>
        {
            save.Enabled = false;
            var ok = RunSafe(() =>
            {
                var bid = Convert.ToInt64(combo.SelectedValue);
                if (staff) loans.RequestLoanForStudent(user, who!.Text, bid, date.Value, (int)days.Value, handOver!.Checked);
                else loans.RequestLoan(user, bid, date.Value, (int)days.Value);
            });
            if (ok)
            {
                MessageView.Info(staff ? "L'emprunt a été enregistré pour l'étudiant."
                                      : $"Votre demande est enregistrée.\nPassez récupérer le livre le {date.Value:dd/MM/yyyy} (au plus tard 24 h après).",
                    "Emprunt enregistré");
                f.DialogResult = DialogResult.OK; f.Close();
            }
            else Check();
        };

        var cancel = MiniButton("Annuler", 30, 385 + shift, 130, () => f.Close(), false, 42);
        f.Controls.Add(cancel); f.Controls.Add(save);
        f.AcceptButton = save; f.CancelButton = cancel;

        // ⚠ La présélection se fait APRÈS l'affichage : avant, WinForms l'ignore
        f.Shown += (_, _) =>
        {
            if (bookId is long pid)
            {
                var index = books.FindIndex(b => b.Id == pid);
                if (index >= 0) combo.SelectedIndex = index;
            }
            if (staff) who!.Focus();
            Check();
        };

        if (f.ShowDialog(this) == DialogResult.OK) onSaved();
    }

    // ---------- Réservations ----------

    private void ReserveOnMap(Action onSaved)
    {
        var room = reservations.GetActivePlaces().Where(p => p.ZoneName == "Salle des tables").ToList();
        using var f = CreateDialog("Choisissez votre place", 760, 680);

        var date = new DateTimePicker { MinDate = DateTime.Today, Format = DateTimePickerFormat.Short };
        var start = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Value = DateTime.Today.AddHours(9) };
        var end = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Value = DateTime.Today.AddHours(11) };
        var free = new Pill { Bounds = new Rectangle(596, 19, 144, 28) };
        var map = new SeatMapControl { Bounds = new Rectangle(20, 60, 720, 550) };
        if (DateTime.Now.Hour >= 9)
        {
            start.Value = DateTime.Now;
            end.Value = DateTime.Now.Hour >= 22 ? DateTime.Today.AddHours(23).AddMinutes(59) : DateTime.Now.AddHours(2);
        }
        var choice = new Label { Text = "Cliquez sur une chaise libre.", Bounds = new Rectangle(25, 630, 450, 30), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = navy };
        var save = PrimaryButton("Réserver cette place", 525, 620, 215);
        save.Enabled = false;

        void Reload()
        {
            var s = start.Value.ToString("HH:mm");
            var e = end.Value.ToString("HH:mm");
            bool valid = string.CompareOrdinal(e, s) > 0
                && date.Value.Date + TimeSpan.Parse(e) > DateTime.Now
                && date.Value.Date + TimeSpan.Parse(s).Add(TimeSpan.FromMinutes(30)) >= DateTime.Now;
            var taken = valid ? reservations.GetTakenPlaces(date.Value, s, e) : new();
            map.SetSeats(room,
                taken.Select(t => t.PlaceId).ToHashSet(),
                taken.Where(t => t.StudentId == user.Id).Select(t => t.PlaceId).ToHashSet(),
                valid);
            free.SetColors(valid ? Theme.Good : Theme.Bad);
            free.Text = valid ? $"{map.FreeCount} places libres" : "Créneau invalide";
        }

        map.SelectionChanged += () =>
        {
            save.Enabled = map.Selected is not null;
            choice.Text = map.Selected is { } p ? $"Votre choix : {SeatMapControl.Describe(p)}" : "Cliquez sur une chaise libre.";
        };
        date.ValueChanged += (_, _) => Reload();
        start.ValueChanged += (_, _) => Reload();
        end.ValueChanged += (_, _) => Reload();
        save.Click += (_, _) =>
        {
            if (map.Selected is not { } p) return;
            Reservation? created = null;
            if (RunSafe(() => created = reservations.Create(user, p.Id, date.Value, start.Value.ToString("HH:mm"), end.Value.ToString("HH:mm"))))
            {
                ShowReservationDetails(created!);
                f.DialogResult = DialogResult.OK;
                f.Close();
            }
            else Reload();
        };

        f.Controls.AddRange(new Control[]
        {
            new Label { Text = "Date", Bounds = new Rectangle(25, 23, 42, 24), ForeColor = Theme.Ink }, new InputFrame(date, new Rectangle(68, 14, 150, 38), Icon24.Calendar),
            new Label { Text = "Début", Bounds = new Rectangle(236, 23, 44, 24), ForeColor = Theme.Ink }, new InputFrame(start, new Rectangle(282, 14, 124, 38), Icon24.Clock),
            new Label { Text = "Fin", Bounds = new Rectangle(424, 23, 28, 24), ForeColor = Theme.Ink }, new InputFrame(end, new Rectangle(454, 14, 124, 38), Icon24.Clock),
            free, map, choice, save
        });
        reservations.RunAutomaticRules();
        Reload();
        if (f.ShowDialog(this) == DialogResult.OK) onSaved();
    }

    // ---------- Zones & places ----------

    private void ShowSpaces()
    {
        SetPage("Zones & places");
        var grid = CreateGrid(); var bar = Toolbar();
        AddAction(bar, "Actualiser", () => grid.DataSource = PlacesToTable(spaces.GetPlaces()), Icon24.Refresh);
        AddAction(bar, "Ajouter une zone", () => AddZone(grid), Icon24.Plus, true);
        AddAction(bar, "Ajouter une place", () => AddPlace(grid), Icon24.Plus, true);
        AddAction(bar, "Activer / désactiver", () => RunSafe(() => { if (SelectedId(grid) is long id) spaces.TogglePlace(id); grid.DataSource = PlacesToTable(spaces.GetPlaces()); }));
        grid.DataSource = PlacesToTable(spaces.GetPlaces()); AddGridPage(grid, bar);
    }

    private void AddZone(DataGridView grid)
    {
        using var f = CreateDialog("Nouvelle zone", 430, 235);
        var name = AddField(f, "Nom de la zone", 30, 35);
        var type = new ComboBox { Font = new Font("Segoe UI", 10), DropDownStyle = ComboBoxStyle.DropDownList };
        type.Items.AddRange(ZoneTypes.All);
        type.SelectedIndex = 0; f.Controls.Add(new Label { Text = "Type", Bounds = new Rectangle(30, 105, 120, 25), ForeColor = Theme.Ink }); f.Controls.Add(new InputFrame(type, new Rectangle(180, 98, 220, 38)));
        var save = PrimaryButton("Enregistrer", 180, 165, 220);
        save.Click += (_, _) => RunSafe(() => { spaces.AddZone(new Zone { Name = name.Text, Type = type.Text }); f.DialogResult = DialogResult.OK; f.Close(); });
        f.Controls.Add(save); if (f.ShowDialog(this) == DialogResult.OK) grid.DataSource = PlacesToTable(spaces.GetPlaces());
    }

    private void AddPlace(DataGridView grid)
    {
        var zones = spaces.GetZones(); if (zones.Count == 0) return;
        using var f = CreateDialog("Nouvelle place", 430, 235);
        var number = AddField(f, "Numéro", 30, 35);
        var zone = new ComboBox { Font = new Font("Segoe UI", 10), DataSource = zones, DisplayMember = "Name", ValueMember = "Id", DropDownStyle = ComboBoxStyle.DropDownList };
        f.Controls.Add(new Label { Text = "Zone", Bounds = new Rectangle(30, 105, 120, 25), ForeColor = Theme.Ink }); f.Controls.Add(new InputFrame(zone, new Rectangle(180, 98, 220, 38)));
        var save = PrimaryButton("Enregistrer", 180, 165, 220);
        save.Click += (_, _) => RunSafe(() => { spaces.AddPlace(new Place { Number = number.Text, ZoneId = Convert.ToInt64(zone.SelectedValue) }); f.DialogResult = DialogResult.OK; f.Close(); });
        f.Controls.Add(save); if (f.ShowDialog(this) == DialogResult.OK) grid.DataSource = PlacesToTable(spaces.GetPlaces());
    }

    // ---------- Accès & QR ----------

    private void ShowAccess()
    {
        SetPage("Contrôle d'accès & QR Codes");
        var page = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = bg };
        content.Controls.Add(page);
        page.Controls.Add(AccessCard("Entrée", "À afficher à l'entrée de la bibliothèque", AccessCode.Entry, Icon24.Enter, Theme.Accents[1]));
        page.Controls.Add(AccessCard("Sortie", "À afficher à la sortie de la bibliothèque", AccessCode.Exit, Icon24.Exit, Theme.Accents[2]));
        var note = new Pill
        {
            Text = "L'étudiant ouvre « Réservations » puis « Borne entrée / sortie » et scanne le code affiché : sa réservation du jour est validée. Un nouveau code remplace l'ancien, qui n'est plus accepté.",
            Icon = Icon24.Info, Size = new Size(796, 62), Radius = 10, Margin = new Padding(0, 6, 0, 0), TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5f)
        };
        note.SetColors(Theme.Blue);
        page.Controls.Add(note);
    }

    /// <summary>Carte d'un QR affiché : la vue montre le code, le contrôleur le crée et l'enregistre.</summary>
    private CardPanel AccessCard(string title, string subtitle, string type, Icon24 icon, Color accent)
    {
        var card = new CardPanel { Size = new Size(390, 432), Margin = new Padding(0, 0, 16, 8) };
        card.Decor = g => Theme.IconTile(g, new RectangleF(22, 20, 46, 46), icon, accent);
        card.Controls.Add(new Label { Text = title, Bounds = new Rectangle(78, 17, 290, 28), Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = navy });
        card.Controls.Add(new Label { Text = subtitle, Bounds = new Rectangle(79, 46, 300, 20), ForeColor = Theme.Muted });
        var picture = new PictureBox { Bounds = new Rectangle(95, 80, 200, 200), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };
        picture.Paint += (_, e) => { if (picture.Image is null) Theme.IconTile(e.Graphics, new RectangleF(50, 50, 100, 100), Icon24.Qr, Theme.Muted); };
        var created = new Label { Bounds = new Rectangle(20, 284, 350, 22), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Muted };
        var text = new TextBox { ReadOnly = true, BackColor = Color.White, Font = new Font("Segoe UI", 8.5f), TextAlign = HorizontalAlignment.Center };
        card.Controls.AddRange(new Control[] { picture, created, new InputFrame(text, new Rectangle(22, 312, 344, 38)) });

        void Display(AccessCode? code)
        {
            created.Text = code is null ? "Aucun code pour le moment" : $"Code créé le {code.CreatedAt:dd/MM/yyyy à HH:mm}";
            text.Text = code?.Content ?? "";
            if (code is not null) GenerateQr(code.Content, picture);
            picture.Invalidate();
        }
        var generate = PrimaryButton($"Générer le QR {(type == AccessCode.Exit ? "de sortie" : "d'entrée")}", 22, 366, 344);
        generate.Icon = Icon24.Qr;
        generate.Click += (_, _) => RunSafe(() =>
        {
            if (access.GetCode(type) is not null && !Confirm("Générer un nouveau code ? L'ancien code affiché ne sera plus accepté.")) return;
            Display(access.Generate(user, type));
        });
        card.Controls.Add(generate);
        Display(access.GetCode(type));
        return card;
    }

    private void GenerateQr(string value, PictureBox picture)
    {
        using var generator = new QRCodeGenerator(); using var data = generator.CreateQrCode(value, QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(data); using var ms = new MemoryStream(qr.GetGraphic(8)); picture.Image = Image.FromStream(ms);
    }

    // ---------- Notifications ----------

    private void ShowNotifications()
    {
        SetPage("Centre de notifications");
        var grid = CreateGrid(); var bar = Toolbar();
        grid.Tag = "Aucune notification pour le moment.";
        grid.DataBindingComplete += (_, _) =>
        {
            foreach (var (name, weight) in new[] { ("Message", 420), ("Date", 90), ("État", 60) })
                if (grid.Columns[name] is { } column) column.FillWeight = weight;
        };
        grid.RowTemplate.Height = 54;
        AddAction(bar, "Actualiser", Reload, Icon24.Refresh);
        AddAction(bar, "Marquer comme lues", () => { notifications.MarkAllRead(user); Reload(); }, Icon24.Check);
        void Reload() => grid.DataSource = NotificationsToTable(notifications.GetNotifications(user));
        AddAction(bar, "Marquer la sélection lue", () => RunSafe(() => { notifications.MarkRead(user, RequireId(grid, "une notification")); Reload(); }));
        AddAction(bar, "Supprimer", () => RunSafe(() => { var id = RequireId(grid, "une notification"); if (Confirm("Supprimer cette notification ?")) { notifications.Delete(user, id); Reload(); } }));
        if (user.IsLibrarian)
            AddAction(bar, "Envoyer une annonce", () =>
            {
                using var f = CreateDialog("Annonce aux étudiants", 430, 196);
                var box = new TextBox { Multiline = true, MaxLength = 250, Font = new Font("Segoe UI", 10), PlaceholderText = "Votre message…" };
                var send = PrimaryButton("Envoyer", 30, 130, 370);
                send.Click += (_, _) => RunSafe(() => { notifications.Broadcast(user, box.Text); f.Close(); });
                f.Controls.Add(new InputFrame(box, new Rectangle(30, 24, 370, 92))); f.Controls.Add(send); f.ShowDialog(this);
            }, Icon24.Send, true);
        Reload(); AddGridPage(grid, bar);
    }

    // ---------- Outils d'interface ----------

    private FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, BackColor = bg, WrapContents = true, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowOnly, Padding = new Padding(0, 0, 0, 8) };
        foreach (var c in controls)
        {
            // les champs de saisie sont placés dans un cadre arrondi, à la hauteur des boutons
            var item = c is TextBox or ComboBox ? new InputFrame(c, new Rectangle(0, 0, c.Width + 46, 40), c is TextBox ? Icon24.Search : Icon24.List) : c;
            item.Margin = new Padding(0, c is CheckBox ? 4 : 0, 10, 6);
            bar.Controls.Add(item);
        }
        return bar;
    }

    private static ModernButton AddAction(Control parent, string text, Action action, Icon24 icon = Icon24.None, bool primary = false)
    {
        var b = new ModernButton { Text = text, Icon = icon, AutoSize = true, MinimumSize = new Size(0, 40), Margin = new Padding(0, 0, 8, 6), Padding = new Padding(14, 0, 14, 0), BackColor = primary ? Theme.Primary : Color.White, ForeColor = primary ? Color.White : Theme.Blue.Text, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        b.Click += (_, _) => action(); parent.Controls.Add(b);
        return b;
    }

    /// <summary>Page « barre d'actions + tableau » : le tableau est posé sur une carte blanche.</summary>
    private void AddGridPage(DataGridView grid, Control bar)
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 12, 14) };
        card.Controls.Add(grid);
        content.Controls.Add(card);
        content.Controls.Add(bar);
        card.BringToFront();
    }

    private DataGridView CreateGrid(Icon24 emptyIcon = Icon24.List)
    {
        var g = new ModernGrid { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        Theme.StyleGrid(g, emptyIcon);
        // la colonne Id reste utilisable en interne mais n'est pas affichée
        g.DataBindingComplete += (_, _) => { if (g.Columns["Id"] is { } id) id.Visible = false; };
        return g;
    }

    private static long? SelectedId(DataGridView grid)
    {
        if (grid.CurrentRow is null || !grid.Columns.Contains("Id")) return null;
        return long.TryParse(grid.CurrentRow.Cells["Id"].Value?.ToString(), out var id) ? id : null;
    }

    // Message clair quand rien n'est sélectionné (au lieu de ne rien faire)
    private static long RequireId(DataGridView grid, string what) =>
        SelectedId(grid) ?? throw new InvalidOperationException($"Sélectionnez d'abord {what} dans la liste.");

    private static Form CreateDialog(string title, int width, int height) => new() { Text = title, ClientSize = new Size(width, height), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = Color.White, Font = new Font("Segoe UI", 9) };

    private static TextBox AddField(Form form, string label, int x, int y)
    {
        form.Controls.Add(new Label { Text = label, Bounds = new Rectangle(x, y + 6, 135, 25), ForeColor = Theme.Ink });
        var t = new TextBox { Font = new Font("Segoe UI", 10) };
        form.Controls.Add(new InputFrame(t, new Rectangle(x + 150, y - 2, form.ClientSize.Width - x - 150 - (form.ClientSize.Width > 450 ? 50 : 30), 38)));
        return t;
    }

    private static ModernButton PrimaryButton(string text, int x, int y, int width) => new()
    {
        Text = text, Bounds = new Rectangle(x, y, width, 42), BackColor = Theme.Primary, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
    };

    // Petit bouton utilisé dans les cartes et les fiches
    private static ModernButton MiniButton(string text, int x, int y, int w, Action action, bool primary = false, int h = 32)
    {
        var b = new ModernButton
        {
            Text = text,
            Bounds = new Rectangle(x, y, w, h),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            BackColor = primary ? Theme.Primary : Color.White,
            ForeColor = primary ? Color.White : Theme.Blue.Text
        };
        b.Click += (_, _) => action();
        return b;
    }

    // Convertit les objets Loan en tableau pour le DataGridView
    private static DataTable LoansToTable(IEnumerable<Loan> list)
    {
        var t = new DataTable();
        t.Columns.Add("Id", typeof(long));
        foreach (var name in new[] { "Étudiant", "Livre", "Récupération", "Retour prévu", "Durée", "Statut", "Remarque" })
            t.Columns.Add(name, typeof(string));
        var today = DateTime.Today;
        foreach (var l in list)
            t.Rows.Add(l.Id, l.StudentName, l.BookTitle, l.PickupDate.ToString("dd/MM/yyyy"),
                       l.DueDate.ToString("dd/MM/yyyy"), $"{l.Days} j", l.Status, l.Remark(today));
        return t;
    }

    // Convertit les objets Book en tableau pour le DataGridView
    private static DataTable BooksToTable(IEnumerable<Book> list)
    {
        var t = new DataTable();
        t.Columns.Add("Id", typeof(long));
        foreach (var name in new[] { "Livre", "Auteur", "ISBN" }) t.Columns.Add(name, typeof(string));
        t.Columns.Add("Exemplaires", typeof(int));
        t.Columns.Add("Disponibles", typeof(int));
        foreach (var b in list) t.Rows.Add(b.Id, b.Title, b.Author, b.Isbn, b.Copies, b.AvailableCopies);
        return t;
    }

    // Convertit les objets Place en tableau pour le DataGridView
    private static DataTable PlacesToTable(IEnumerable<Place> list)
    {
        var t = new DataTable();
        t.Columns.Add("Id", typeof(long));
        foreach (var name in new[] { "Place", "Zone", "Type", "État" })
            t.Columns.Add(name, typeof(string));
        foreach (var p in list)
            t.Rows.Add(p.Id, p.Number, p.ZoneName, p.ZoneType, p.StateLabel);
        return t;
    }

    // Convertit les objets Notification en tableau pour le DataGridView
    private static DataTable NotificationsToTable(IEnumerable<Notification> list)
    {
        var t = new DataTable();
        t.Columns.Add("Id", typeof(long));
        foreach (var name in new[] { "Message", "Date", "État" })
            t.Columns.Add(name, typeof(string));
        foreach (var n in list)
            t.Rows.Add(n.Id, n.Message, n.SentAt.ToString("dd/MM/yyyy HH:mm"), n.StateLabel);
        return t;
    }

    private bool RunSafe(Action action)
    {
        try { action(); return true; }
        catch (Exception ex) { MessageView.Warn(ex.Message, "Bibliothèque ITBS"); return false; }
    }

    private static bool Confirm(string message) => MessageView.Ask(message);
}