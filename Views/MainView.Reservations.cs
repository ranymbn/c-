using BibliothequeITBS.Models;
using System.Drawing;

namespace BibliothequeITBS.Views;

public sealed partial class MainView
{
    private void ShowReservations()
    {
        SetPage("Réservations de places");
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = bg };
        var bar = Toolbar();
        int filter = 0;   // 0 = en cours et à venir, 1 = historique
        var tabs = new List<ModernButton>();

        void Reload()
        {
            RunAutomaticRules();
            var list = reservations.GetReservations(user)
                .Where(r => (r.Status is ReservationStatus.Confirmed or ReservationStatus.Present or ReservationStatus.Pending) == (filter == 0))
                .ToList();
            if (filter == 0) list = list.OrderBy(r => r.Date).ThenBy(r => r.Start).ToList();

            foreach (var old in flow.Controls.Cast<Control>().ToList()) old.Dispose();
            foreach (var r in list)
            {
                var card = new ReservationCard(r, user.IsLibrarian);
                var id = r.Id;
                card.Click += (_, _) =>
                {
                    RunSafe(() => ShowReservationDetails(reservations.GetDetails(id, user)));
                    BeginInvoke(Reload);   // après le clic, car Reload détruit la carte
                };
                flow.Controls.Add(card);
            }
            if (list.Count == 0)
                flow.Controls.Add(new Label { Text = filter == 0 ? "Aucune réservation à venir." : "Aucun historique pour le moment.", AutoSize = true, Margin = new Padding(12, 24, 0, 0), ForeColor = Theme.Muted, Font = new Font("Segoe UI", 11) });

            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].BackColor = i == filter ? navy : Color.White;
                tabs[i].ForeColor = i == filter ? Color.White : navy;
            }
            ShowAlerts();
        }

        tabs.Add(AddAction(bar, "À venir", () => { filter = 0; Reload(); }));
        tabs.Add(AddAction(bar, "Historique", () => { filter = 1; Reload(); }));
        if (!user.IsLibrarian)
        {
            AddAction(bar, "Réserver sur le plan", () => ReserveOnMap(Reload), Icon24.Plus, true);
        }
        AddAction(bar, "Borne entrée / sortie", () => { ShowAccessTerminal(); Reload(); }, Icon24.Qr);
        content.Controls.Add(flow); content.Controls.Add(bar);
        Reload();
    }

    private void ShowReservationDetails(Reservation r)
    {
        using var f = CreateDialog("Détails de la réservation", 400, 600);
        var (accent, fill) = ReservationCard.Colors(r.Status);
        bool owner = r.StudentId == user.Id;

        f.Controls.Add(new Label { Text = $"Place {r.PlaceNumber}", Bounds = new Rectangle(25, 18, 230, 38), Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = navy });
        f.Controls.Add(new Pill { Text = r.Status, Bounds = new Rectangle(265, 24, 110, 28), ForeColor = accent, BackColor = fill });

        var lines = $"Zone : {r.ZoneName}\nÉtudiant : {r.StudentName}\nDate : {r.Date:dd/MM/yyyy}\nHoraire : {r.Start} – {r.End}\n"
                  + $"Entrée : {(r.EnteredAt is { } a ? a.ToString("HH:mm") : "—")}     Sortie : {(r.ExitedAt is { } b ? b.ToString("HH:mm") : "—")}";
        f.Controls.Add(new Label { Text = lines, Bounds = new Rectangle(27, 68, 350, 115), Font = new Font("Segoe UI", 10.5f), ForeColor = navy });

        string? code = r.Status switch
        {
            ReservationStatus.Confirmed when owner => $"ITBS|{AccessCode.Entry}|{r.QrEntry}",
            ReservationStatus.Present when owner => $"ITBS|{AccessCode.Exit}|{r.QrExit}",
            _ => null
        };
        var message = r.Status switch
        {
            ReservationStatus.Confirmed => $"QR d'entrée : valable de {r.StartsAt.AddMinutes(-15):HH:mm} à {r.StartsAt.AddMinutes(30):HH:mm}",
            ReservationStatus.Present => $"QR de sortie : à scanner en partant, avant {r.EndsAt.AddMinutes(15):HH:mm}",
            ReservationStatus.Expired => "Réservation expirée : aucune entrée dans le délai.",
            ReservationStatus.Cancelled => "Cette réservation a été annulée.",
            _ => r.ExitedAt is null ? "Terminée sans scan de sortie." : "Terminée. Merci de votre visite."
        };
        f.Controls.Add(new Pill { Text = message, Bounds = new Rectangle(25, 190, 350, 50), Radius = 10, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = accent, BackColor = fill });

        if (code is not null)
        {
            var picture = new PictureBox { Bounds = new Rectangle(90, 250, 220, 220), SizeMode = PictureBoxSizeMode.Zoom };
            GenerateQr(code, picture);
            f.Controls.Add(picture);
            f.Controls.Add(new InputFrame(new TextBox { Text = code, ReadOnly = true, BackColor = Color.White, Font = new Font("Segoe UI", 8.5f), TextAlign = HorizontalAlignment.Center }, new Rectangle(25, 480, 350, 38)));
        }

        if (r.Status is ReservationStatus.Confirmed or ReservationStatus.Pending)
            f.Controls.Add(MiniButton("Annuler la réservation", 25, 535, 180, () =>
            {
                if (Confirm("Annuler cette réservation ?") && RunSafe(() => reservations.Cancel(r.Id, user))) f.Close();
            }, false, 42));
        var close = PrimaryButton("Fermer", 215, 535, 160);
        close.Click += (_, _) => f.Close();
        f.Controls.Add(close);
        f.CancelButton = close;
        f.ShowDialog(this);
    }

    private void ShowAccessTerminal()
    {
        using var f = CreateDialog("Borne entrée / sortie", 460, 316);
        f.Paint += (_, e) => Theme.IconTile(e.Graphics, new RectangleF(198, 24, 64, 64), Icon24.Qr, blue);
        var input = new TextBox { Font = new Font("Segoe UI", 10), PlaceholderText = "Scannez le QR Code (ou collez le code)" };
        var check = PrimaryButton("Valider", 30, 246, 400);
        check.Click += (_, _) =>
        {
            RunSafe(() =>
            {
                var (r, exit) = reservations.Scan(input.Text, user);
                MessageView.Info($"{(exit ? "Sortie enregistrée. Au revoir" : "Entrée acceptée. Bienvenue")}, {r.StudentName}.\nPlace {r.PlaceNumber}.",
                    exit ? "Sortie enregistrée" : "Entrée acceptée");
            });
            input.Clear(); input.Focus();
        };
        f.Controls.AddRange(new Control[]
        {
            new Label { Text = "Présentez votre QR Code", Bounds = new Rectangle(30, 98, 400, 28), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = navy },
            new Label { Text = user.IsLibrarian ? "QR personnel de la réservation de l'étudiant." : "QR de votre réservation, ou QR affiché à l'entrée ou à la sortie.", Bounds = new Rectangle(30, 128, 400, 24), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Muted },
            new InputFrame(input, new Rectangle(30, 178, 400, 44), Icon24.Qr), check
        });
        f.AcceptButton = check;
        f.Shown += (_, _) => input.Focus();
        f.ShowDialog(this);
    }
}
