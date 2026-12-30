namespace BibliothequeITBS.Models;

public static class ReservationStatus
{
    public const string Pending = "En attente";
    public const string Confirmed = "Confirmée";
    public const string Present = "Présent";
    public const string Cancelled = "Annulée";
    public const string Expired = "Expirée";
    public const string Completed = "Terminée";
}

public sealed class Reservation
{
    public long Id { get; set; }
    public long StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public long PlaceId { get; set; }
    public string PlaceNumber { get; set; } = "";
    public string ZoneName { get; set; } = "";
    public DateTime Date { get; set; }
    public string Start { get; set; } = "09:00";     // format HH:mm
    public string End { get; set; } = "11:00";       // format HH:mm
    public string Status { get; set; } = ReservationStatus.Pending;
    public string QrEntry { get; set; } = "";
    public string QrExit { get; set; } = "";
    public DateTime? EnteredAt { get; set; }
    public DateTime? ExitedAt { get; set; }

    public static Reservation Create(long studentId, long placeId, DateTime date, string start, string end)
    {
        var reservation = new Reservation
        {
            StudentId = studentId,
            PlaceId = placeId,
            Date = date.Date,
            Start = start,
            End = end,
            Status = ReservationStatus.Confirmed,   // confirmation automatique
            QrEntry = Guid.NewGuid().ToString("N"),
            QrExit = Guid.NewGuid().ToString("N")
        };
        reservation.Validate();
        return reservation;
    }

    public void Validate()
    {
        if (!TimeSpan.TryParse(Start, out var s) || !TimeSpan.TryParse(End, out var e))
            throw new InvalidOperationException("Les heures saisies sont invalides.");
        if (e <= s)
            throw new InvalidOperationException("L'heure de fin doit être après l'heure de début.");
        if (Date < DateTime.Today)
            throw new InvalidOperationException("La date de réservation ne peut pas être dans le passé.");
        if (Date.Date + e <= DateTime.Now)
            throw new InvalidOperationException("Ce créneau est déjà terminé.");
        if (Date.Date + s.Add(TimeSpan.FromMinutes(30)) < DateTime.Now)
            throw new InvalidOperationException("Ce créneau a commencé depuis plus de 30 minutes. Choisissez une heure de début plus tard.");
    }

    public DateTime StartsAt => Date.Date + TimeSpan.Parse(Start);
    public DateTime EndsAt => Date.Date + TimeSpan.Parse(End);

    /// <summary>Lève une erreur claire si le QR d'entrée n'est pas (ou plus) utilisable.</summary>
    public void EnsureEntryAllowed()
    {
        var problem = Status switch
        {
            ReservationStatus.Confirmed => null,
            ReservationStatus.Expired => "Réservation expirée : l'entrée devait être faite dans les 30 minutes après le début.",
            ReservationStatus.Cancelled => "Cette réservation a été annulée.",
            ReservationStatus.Completed => "Cette réservation est terminée.",
            ReservationStatus.Present => "L'entrée est déjà enregistrée pour cette réservation.",
            _ => $"Entrée impossible : la réservation est « {Status} »."
        };
        if (problem is not null) throw new InvalidOperationException(problem);
    }

    public void CheckIn(DateTime now)
    {
        EnsureEntryAllowed();
        if (now < StartsAt.AddMinutes(-15))
            throw new InvalidOperationException($"Trop tôt : l'entrée ouvre le {StartsAt.AddMinutes(-15):dd/MM/yyyy à HH:mm}.");
        if (now > StartsAt.AddMinutes(30) || now >= EndsAt)
            throw new InvalidOperationException("Réservation expirée : le délai d'entrée est dépassé.");
        Status = ReservationStatus.Present;
    }

    /// <summary>Sortie : seulement après une entrée. La place est libérée tout de suite.</summary>
    public void CheckOut()
    {
        var problem = Status switch
        {
            ReservationStatus.Present => null,
            ReservationStatus.Confirmed => "Sortie impossible : l'entrée n'a pas encore été enregistrée.",
            ReservationStatus.Completed => "Cette réservation est déjà terminée.",
            _ => $"Sortie impossible : la réservation est « {Status} »."
        };
        if (problem is not null) throw new InvalidOperationException(problem);
        Status = ReservationStatus.Completed;
    }

    /// <summary>Le bibliothécaire gère toutes les réservations, l'étudiant seulement les siennes.</summary>
    public void EnsureManagedBy(AppUser user)
    {
        if (!user.IsLibrarian && StudentId != user.Id)
            throw new InvalidOperationException("Cette réservation ne vous appartient pas.");
    }

    public void Confirm()
    {
        if (Status != ReservationStatus.Pending)
            throw new InvalidOperationException($"Impossible de confirmer : la réservation est « {Status} ».");
        Status = ReservationStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status is not (ReservationStatus.Pending or ReservationStatus.Confirmed))
            throw new InvalidOperationException($"Impossible d'annuler : la réservation est « {Status} ».");
        Status = ReservationStatus.Cancelled;
    }
}
