namespace BibliothequeITBS.Models;

/// <summary>Les cinq statuts possibles d'un emprunt (valeurs enregistrées dans la colonne Emprunt.Statut).</summary>
public static class LoanStatus
{
    public const string Pending = "En attente";     // demandé, pas encore récupéré
    public const string InProgress = "En cours";    // récupéré, le livre est sorti
    public const string Late = "En retard";         // date de retour dépassée
    public const string Returned = "Retourné";      // livre rendu
    public const string Cancelled = "Annulé";       // annulé (par l'étudiant ou automatiquement après 24 h)

    /// <summary>Tous les statuts, dans l'ordre d'affichage (utile pour les filtres).</summary>
    public static readonly string[] All = { Pending, InProgress, Late, Returned, Cancelled };

    /// <summary>Un emprunt actif immobilise ou immobilisera un exemplaire.</summary>
    public static bool IsActive(string status) => status is Pending or InProgress or Late;
}