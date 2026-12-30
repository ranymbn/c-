namespace BibliothequeITBS.Models;



public sealed class Loan
{
    public const int MaxDays = 60;

    public long Id { get; set; }
    public long StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string StudentMatricule { get; set; } = "";
    public long BookId { get; set; }
    public string BookTitle { get; set; } = "";
    public DateTime RequestDate { get; set; }
    public DateTime PickupDate { get; set; }
    public int Days { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnedDate { get; set; }
    public string Status { get; set; } = LoanStatus.Pending;

    public static Loan Create(long studentId, long bookId, DateTime pickup, int days, bool handedOverNow)
    {
        var loan = new Loan
        {
            StudentId = studentId,
            BookId = bookId,
            RequestDate = DateTime.Now,
            PickupDate = pickup.Date,
            Days = days,
            DueDate = ComputeDueDate(pickup, days),
            Status = handedOverNow ? LoanStatus.InProgress : LoanStatus.Pending
        };
        loan.Validate();
        return loan;
    }

    /// <summary>Date de retour prévue : un seul endroit pour cette règle (utilisé aussi par l'écran pour l'aperçu).</summary>
    public static DateTime ComputeDueDate(DateTime pickup, int days) => pickup.Date.AddDays(days);

    public void Validate()
    {
        if (Days < 1 || Days > MaxDays)
            throw new InvalidOperationException($"La durée doit être comprise entre 1 et {MaxDays} jours.");
        if (PickupDate < DateTime.Today)
            throw new InvalidOperationException("La date de récupération ne peut pas être dans le passé.");
    }

    // ---------- Changements d'état ----------

    public void Accept()
    {
        if (Status != LoanStatus.Pending)
            throw new InvalidOperationException($"Impossible d'accepter : l'emprunt est « {Status} ».");
        Status = LoanStatus.InProgress;
    }

    public void Return(DateTime now)
    {
        if (Status is not (LoanStatus.InProgress or LoanStatus.Late))
            throw new InvalidOperationException($"Impossible d'enregistrer un retour : l'emprunt est « {Status} ».");
        Status = LoanStatus.Returned;
        ReturnedDate = now;
    }

    public void Cancel()
    {
        if (Status != LoanStatus.Pending)
            throw new InvalidOperationException("Seule une demande « En attente » (non encore récupérée) peut être annulée.");
        Status = LoanStatus.Cancelled;
    }

    // ---------- Règles de lecture ----------

    /// <summary>Cet emprunt immobilise-t-il un exemplaire ce jour-là ? (un retard bloque toujours)</summary>
    public bool Blocks(DateTime day) =>
        Status == LoanStatus.Late || (day.Date >= PickupDate.Date && day.Date <= DueDate.Date);

    public string Remark(DateTime today) => Status switch
    {
        LoanStatus.Pending => $"À récupérer avant le {PickupDate.AddHours(24):dd/MM/yyyy}",
        LoanStatus.InProgress => DueDate.Date > today.Date
            ? $"À rendre dans {(DueDate.Date - today.Date).Days} jour(s)"
            : "À rendre aujourd'hui",
        LoanStatus.Late => $"En retard de {(today.Date - DueDate.Date).Days} jour(s)",
        LoanStatus.Returned => $"Rendu le {ReturnedDate:dd/MM/yyyy}",
        _ => ""
    };
}