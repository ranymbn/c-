using BibliothequeITBS.Controllers;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Views;

public sealed class RegisterView : Form
{
    private readonly AuthController controller = new();
    private readonly TextBox fullName = new();
    private readonly TextBox matricule = new();
    private readonly TextBox email = new();
    private readonly TextBox username = new();
    private readonly TextBox password = new();
    private readonly TextBox confirm = new();

    public string CreatedUsername { get; private set; } = "";

    public RegisterView()
    {
        Text = "Bibliothèque ITBS | Inscription";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        ClientSize = new Size(500, 675);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10);

        Controls.Add(new Label { Text = "Créer un compte étudiant", Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Theme.Navy, AutoSize = true, Location = new Point(46, 26) });
        Controls.Add(new Label { Text = "Renseignez vos informations pour accéder à la bibliothèque.", ForeColor = Theme.Muted, AutoSize = true, Location = new Point(50, 72) });

        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Theme.Primary });

        AddRow("Nom complet", fullName, 110);
        AddRow("Matricule ITBS", matricule, 182);
        AddRow("Adresse e-mail", email, 254);
        AddRow("Identifiant de connexion", username, 326);
        AddRow("Mot de passe (6 caractères minimum)", password, 398, true);
        AddRow("Confirmer le mot de passe", confirm, 470, true);
        fullName.MaxLength = 80; matricule.MaxLength = 20; email.MaxLength = 120; username.MaxLength = 30;
        password.MaxLength = 64; confirm.MaxLength = 64;

        var show = new CheckBox { Text = "Afficher les mots de passe", AutoSize = true, Location = new Point(50, 540), ForeColor = Theme.Muted };
        show.CheckedChanged += (_, _) => { password.UseSystemPasswordChar = !show.Checked; confirm.UseSystemPasswordChar = !show.Checked; };

        var submit = new ModernButton { Text = "Créer mon compte", Bounds = new Rectangle(50, 575, 400, 46), BackColor = Theme.Primary, ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        submit.Click += (_, _) => Submit();

        var back = new ModernButton { Text = "Retour à la connexion", Bounds = new Rectangle(50, 628, 400, 36), BackColor = Color.White, ForeColor = Theme.Primary, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        back.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[] { show, submit, back });
        AcceptButton = submit; CancelButton = back;
        Shown += (_, _) => fullName.Focus();
    }

    private void AddRow(string label, TextBox box, int y, bool secret = false)
    {
        Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(50, y), Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(65, 80, 100) });
        box.Font = new Font("Segoe UI", 10.5f);
        box.UseSystemPasswordChar = secret;
        var icon = secret ? Icon24.Lock : box == email ? Icon24.Send : box == matricule ? Icon24.Tag : Icon24.User;
        Controls.Add(new InputFrame(box, new Rectangle(50, y + 21, 400, 40), icon));
    }

    private void Submit()
    {
        try
        {
            // la vue instancie le modèle avec les valeurs du formulaire
            var student = new AppUser
            {
                Nom = fullName.Text,
                Matricule = matricule.Text,
                Email = email.Text,
                Identifiant = username.Text
            };

            controller.Register(student, password.Text, confirm.Text);

            CreatedUsername = student.Identifiant;      // déjà nettoyé (espaces retirés) par le controller
            MessageView.Info("Votre compte a été créé. Vous pouvez maintenant vous connecter.", "Inscription réussie");
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex)
        {
            MessageView.Warn(ex.Message, "Inscription impossible");
        }
    }
}