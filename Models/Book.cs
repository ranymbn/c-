using System.Text.RegularExpressions;

namespace BibliothequeITBS.Models;

public sealed class Book
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public int Copies { get; set; } = 1;
    public long CategoryId { get; set; }
    public bool IsActive { get; set; } = true;      // false = retiré du prêt par le bibliothécaire

    // Lecture seule (remplies par BookRepository)
    public string CategoryName { get; set; } = "";
    public int AvailableCopies { get; set; }        // exemplaires libres AUJOURD'HUI
    public int ActiveLoans { get; set; }            // emprunts en attente / en cours / en retard
    public DateTime? NextReturn { get; set; }

    public bool IsWithdrawn => !IsActive;

    public string LoanLabel => $"{Title}  —  " +
        (AvailableCopies > 0 ? $"disponible aujourd'hui ({AvailableCopies})" : "indisponible aujourd'hui");

    /// <summary>Date proposée par défaut pour l'emprunt : aujourd'hui si un exemplaire est libre, sinon le lendemain du prochain retour.</summary>
    public DateTime SuggestedPickupDate()
    {
        var today = DateTime.Today;
        return AvailableCopies > 0 || NextReturn is null || NextReturn.Value.Date < today
            ? today
            : NextReturn.Value.Date.AddDays(1);
    }

    public void Normalize()
    {
        Title = Regex.Replace((Title ?? "").Trim(), @"\s+", " ");
        Author = Regex.Replace((Author ?? "").Trim(), @"\s+", " ");
        Isbn = (Isbn ?? "").Trim();
    }

    public void Validate()
    {
        if (Title.Length == 0) throw new InvalidOperationException("Le titre du livre est obligatoire.");
        if (Author.Length == 0) throw new InvalidOperationException("L'auteur du livre est obligatoire.");
        if (Copies < 1) throw new InvalidOperationException("Le livre doit avoir au moins 1 exemplaire.");
        if (CategoryId <= 0) throw new InvalidOperationException("Choisissez une catégorie.");
    }
}