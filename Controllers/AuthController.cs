using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class AuthController
{
    private readonly UserRepository users = new();

    public AppUser? Login(string username, string password) =>
        users.FindByCredentials(username, AppUser.HashPassword(password));

    public void Register(AppUser user, string password, string confirm)
    {
        user.Normalize();
        user.Role = Roles.Student;                       // une inscription crée toujours un étudiant
        user.ValidateRegistration(password, confirm);

        if (users.UsernameExists(user.Identifiant)) throw new InvalidOperationException("Cet identifiant est déjà utilisé.");
        if (users.MatriculeExists(user.Matricule)) throw new InvalidOperationException("Ce matricule est déjà inscrit.");
        if (users.EmailExists(user.Email)) throw new InvalidOperationException("Cette adresse e-mail est déjà utilisée.");

        user.PasswordHash = AppUser.HashPassword(password);
        users.Add(user);

        var notifications = new NotificationRepository();
        notifications.NotifyStaff($"Nouveau compte étudiant : {user.Nom}.");
        if (users.FindByCredentials(user.Identifiant, user.PasswordHash) is { } created)
            notifications.Add(Notification.For(created.Id, "Bienvenue à la bibliothèque ITBS !"));
    }
}