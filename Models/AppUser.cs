using System.Text.RegularExpressions;

namespace BibliothequeITBS.Models;

public static class Roles
{
    public const string Student = "Etudiant";
    public const string Librarian = "Bibliothecaire";
}

public sealed class AppUser
{
    public long Id { get; set; }
    public string Identifiant { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Role { get; set; } = Roles.Student;
    public string Matricule { get; set; } = "";
    public string Email { get; set; } = "";
    public string Service { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // rempli uniquement à l'inscription

    public bool IsLibrarian => Role == Roles.Librarian;
    public string RoleLabel => IsLibrarian ? "Bibliothécaire" : "Étudiant";

    public void RequireLibrarian()
    {
        if (!IsLibrarian) throw new InvalidOperationException("Action réservée au bibliothécaire.");
    }

    /// <summary>Empreinte SHA-256 du mot de passe (même algorithme que celui du jeu de données de démonstration).</summary>
    public static string HashPassword(string? password) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password ?? "")));

    /// <summary>Nettoie les champs saisis (espaces, majuscules du matricule).</summary>
    public void Normalize()
    {
        Nom = Regex.Replace((Nom ?? "").Trim(), @"\s+", " ");
        Matricule = (Matricule ?? "").Trim().ToUpperInvariant();
        Email = (Email ?? "").Trim();
        Identifiant = (Identifiant ?? "").Trim();
    }

    /// <summary>Règles d'inscription d'un étudiant (les doublons sont vérifiés par le controller).</summary>
    public void ValidateRegistration(string? password, string? confirm)
    {
        password ??= "";
        if (Nom.Length < 3)
            throw new InvalidOperationException("Saisissez votre nom complet (3 caractères minimum).");
        if (!Regex.IsMatch(Matricule, @"^[A-Z0-9-]{3,20}$"))
            throw new InvalidOperationException("Matricule invalide : 3 à 20 lettres ou chiffres (exemple : ITBS002).");
        if (!Regex.IsMatch(Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new InvalidOperationException("Adresse e-mail invalide.");
        if (!Regex.IsMatch(Identifiant, @"^[A-Za-z0-9._-]{3,30}$"))
            throw new InvalidOperationException("Identifiant invalide : 3 à 30 caractères (lettres, chiffres, point, tiret).");
        if (password.Length < 6)
            throw new InvalidOperationException("Le mot de passe doit contenir au moins 6 caractères.");
        if (password != confirm)
            throw new InvalidOperationException("Les deux mots de passe ne sont pas identiques.");
    }
}