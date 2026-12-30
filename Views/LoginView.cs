using BibliothequeITBS.Controllers;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Views;

public sealed class LoginView : Form
{
    private readonly AuthController controller = new();
    private readonly TextBox username = new();
    private readonly TextBox password = new();

    public AppUser? AuthenticatedUser { get; private set; }

    public LoginView()
    {
        Text = "Bibliothèque ITBS | Connexion";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        ClientSize = new Size(940, 590);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10);

        var left = new Panel { Dock = DockStyle.Left, Width = 390, BackColor = Theme.Primary };
        left.Paint += (_, e) =>
        {
            using var fill = new System.Drawing.Drawing2D.LinearGradientBrush(left.ClientRectangle, Theme.Primary, Theme.Violet, 60f);
            e.Graphics.FillRectangle(fill, left.ClientRectangle);
            using var soft = new SolidBrush(Color.FromArgb(28, Color.White));
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillEllipse(soft, 220, -80, 260, 260);
            e.Graphics.FillEllipse(soft, -90, 390, 240, 240);
            Theme.FillRounded(e.Graphics, new RectangleF(50, 64, 62, 62), 17, Color.FromArgb(45, Color.White), Color.FromArgb(90, Color.White));
            Icons.Draw(e.Graphics, Icon24.Book, new RectangleF(65, 79, 32, 32), Color.White);
            // les services proposés
            using var item = new Font("Segoe UI", 10.5f);
            var services = new[] { (Icon24.Book, "Catalogue et emprunts"), (Icon24.Seat, "Réservation d'une place"), (Icon24.Qr, "Entrée et sortie par QR Code") };
            for (int i = 0; i < services.Length; i++)
            {
                Icons.Draw(e.Graphics, services[i].Item1, new RectangleF(54, 372 + i * 38, 20, 20), Color.White);
                TextRenderer.DrawText(e.Graphics, services[i].Item2, item, new Point(84, 371 + i * 38), Color.White);
            }
        };
        var brand = new Label { Text = "ITBS", Font = new Font("Segoe UI", 30, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoSize = true, Location = new Point(122, 66) };
        var titleLeft = new Label { Text = "Bibliothèque\nintelligente", Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, AutoSize = true, Location = new Point(48, 160) };
        var sub = new Label { Text = "Un espace de savoir,\nun accès simplifié.", Font = new Font("Segoe UI", 12), ForeColor = Color.FromArgb(230, 230, 255), BackColor = Color.Transparent, AutoSize = true, Location = new Point(52, 285) };
        var footer = new Label { Text = "IT BUSINESS SCHOOL  •  2026", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.FromArgb(230, 230, 255), BackColor = Color.Transparent, AutoSize = true, Location = new Point(52, 535) };
        left.Controls.AddRange(new Control[] { brand, titleLeft, sub, footer });

        var heading = new Label { Text = "Bienvenue", Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Theme.Navy, AutoSize = true, Location = new Point(465, 95) };
        var desc = new Label { Text = "Connectez-vous pour accéder à votre espace bibliothèque.", Font = new Font("Segoe UI", 10), ForeColor = Theme.Muted, AutoSize = true, Location = new Point(468, 145) };
        var userLabel = FieldLabel("Identifiant", 468, 220);
        username.Font = new Font("Segoe UI", 11); username.Text = "etudiant";
        var passLabel = FieldLabel("Mot de passe", 468, 311);
        password.Font = new Font("Segoe UI", 11); password.UseSystemPasswordChar = true; password.Text = "1234";
        var login = new ModernButton { Text = "Se connecter", Bounds = new Rectangle(468, 428, 390, 48), BackColor = Theme.Primary, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
        login.Click += (_, _) => SignIn();
        var hint = new Label { Text = "Démo étudiant : etudiant / 1234     •     Bibliothécaire : biblio / 1234", Font = new Font("Segoe UI", 8), ForeColor = Theme.Muted, AutoSize = true, Location = new Point(468, 490) };
        Controls.AddRange(new Control[] { left, heading, desc, userLabel, new InputFrame(username, new Rectangle(468, 245, 390, 46), Icon24.User), passLabel, new InputFrame(password, new Rectangle(468, 337, 390, 46), Icon24.Lock), login, hint });
        var show = new CheckBox { Text = "Afficher le mot de passe", AutoSize = true, Location = new Point(468, 392), ForeColor = Theme.Muted };
        show.CheckedChanged += (_, _) => password.UseSystemPasswordChar = !show.Checked;
        Controls.Add(show);
        var register = new LinkLabel { Text = "Pas encore de compte ? Créer un compte étudiant", AutoSize = true, Location = new Point(468, 530), Font = new Font("Segoe UI", 9, FontStyle.Bold), LinkColor = Theme.Primary };
        register.LinkClicked += (_, _) => OpenRegister();
        Controls.Add(register);
        AcceptButton = login;
    }

    private static Label FieldLabel(string text, int x, int y) => new() { Text = text, Location = new Point(x, y), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(65, 80, 100) };

    private void SignIn()
    {
        AuthenticatedUser = controller.Login(username.Text, password.Text);
        if (AuthenticatedUser is null)
        {
            MessageView.Warn("Identifiant ou mot de passe incorrect.", "Connexion refusée");
            password.Clear(); password.Focus();
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
    private void OpenRegister()
    {
        using var f = new RegisterView();
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            username.Text = f.CreatedUsername;   // l'identifiant est prérempli
            password.Clear();
            password.Focus();
        }
    }
}