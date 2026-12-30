using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class ReservationController
{
    private readonly ReservationRepository reservations = new();
    private readonly SpaceRepository spaces = new();
    private readonly NotificationRepository notifications = new();
    private readonly AccessCodeRepository accessCodes = new();

    public List<Reservation> GetReservations(AppUser user) =>
        reservations.Search(user.IsLibrarian ? null : user.Id);

    public List<Place> GetActivePlaces() => spaces.GetActivePlaces();

    public List<(long PlaceId, long StudentId)> GetTakenPlaces(DateTime date, string start, string end) =>
        reservations.GetTakenPlaces(date, start, end);

    public Reservation Create(AppUser user, long placeId, DateTime date, string start, string end)
    {
        var reservation = Reservation.Create(user.Id, placeId, date, start, end);   // instancie + valide (Model)
        var place = spaces.GetPlace(placeId) ?? throw new InvalidOperationException("Cette place n'existe plus.");
        if (!place.IsActive) throw new InvalidOperationException("Cette place est désactivée.");
        if (reservations.GetTakenPlaces(date, start, end).Any(t => t.StudentId == user.Id))
            throw new InvalidOperationException("Vous avez déjà une réservation sur ce créneau.");
        if (reservations.CountConflicts(reservation) > 0)
            throw new InvalidOperationException("Cette place est déjà réservée sur ce créneau.");

        if (!reservations.TryInsert(reservation))
            throw new InvalidOperationException("Cette place vient d'être réservée sur ce créneau. Choisissez-en une autre.");
        notifications.Add(Notification.For(user.Id, $"Réservation confirmée : place {place.Number} le {date:dd/MM/yyyy} de {start} à {end}."));
        notifications.NotifyStaff($"Nouvelle réservation de {user.Nom} : place {place.Number} le {date:dd/MM/yyyy}.");
        return GetDetails(reservations.Search(user.Id).First(r => r.QrEntry == reservation.QrEntry).Id, user);
    }

    public Reservation GetDetails(long id, AppUser user)
    {
        RunAutomaticRules();
        var reservation = reservations.GetById(id) ?? throw new InvalidOperationException("Cette réservation n'existe plus.");
        reservation.EnsureManagedBy(user);
        return reservation;
    }

    /// <summary>Borne : valide le QR personnel d'une réservation, ou le QR affiché par la bibliothèque
    /// (dans ce cas, la réservation est celle de l'étudiant connecté).</summary>
    public (Reservation Reservation, bool Exit) Scan(string scanned, AppUser user)
    {
        RunAutomaticRules();
        var code = (scanned ?? "").Trim().Split('|').Last();
        if (code.Length == 0) throw new InvalidOperationException("QR code inconnu.");
        var libraryCode = accessCodes.GetByCode(code);
        var reservation = libraryCode is not null
            ? FindForLibraryCode(user, libraryCode.IsExit)
            : reservations.GetByCode(code) ?? throw new InvalidOperationException("QR code inconnu.");
        bool exit = libraryCode?.IsExit ?? code == reservation.QrExit;
        var before = reservation.Status;
        try
        {
            if (exit) reservation.CheckOut();
            else reservation.CheckIn(DateTime.Now);
        }
        catch (InvalidOperationException ex)
        {
            reservations.LogAccess(reservation.Id, exit, "Refusé : " + ex.Message);
            throw;
        }
        if (!reservations.UpdateStatus(reservation, before))
            throw new InvalidOperationException("Cette réservation a été modifiée entre-temps. Réessayez.");
        reservations.LogAccess(reservation.Id, exit, "Accepté");
        return (reservation, exit);
    }

    /// <summary>Réservation de l'étudiant concernée par un QR affiché à l'entrée ou à la sortie.</summary>
    private Reservation FindForLibraryCode(AppUser user, bool exit)
    {
        if (user.IsLibrarian)
            throw new InvalidOperationException("Ce QR code est destiné aux étudiants : l'étudiant doit le scanner depuis son compte.");

        var mine = reservations.Search(user.Id).OrderBy(r => r.StartsAt).ToList();
        var present = mine.FirstOrDefault(r => r.Status == ReservationStatus.Present);
        var next = mine.FirstOrDefault(r => r.Status == ReservationStatus.Confirmed && r.Date.Date == DateTime.Today);

        // Sortie sans entrée : on garde la réservation du jour pour que le refus soit expliqué et tracé
        return (exit ? present ?? next : next ?? present)
            ?? throw new InvalidOperationException(exit
                ? "Sortie impossible : aucune entrée n'est enregistrée."
                : "Vous n'avez aucune réservation confirmée aujourd'hui.");
    }

    public void Cancel(long id, AppUser user)
    {
        var reservation = Change(id, user, r => r.Cancel());
        if (user.IsLibrarian)
            notifications.Add(Notification.For(reservation.StudentId,
                $"⚠ Réservation annulée par la bibliothèque : place {reservation.PlaceNumber} le {reservation.Date:dd/MM/yyyy} à {reservation.Start}."));
    }

    // La règle est dans Reservation, l'enregistrement ici
    private Reservation Change(long id, AppUser user, Action<Reservation> transition)
    {
        var reservation = reservations.GetById(id) ?? throw new InvalidOperationException("Cette réservation n'existe plus.");
        reservation.EnsureManagedBy(user);
        var before = reservation.Status;
        transition(reservation);
        if (!reservations.UpdateStatus(reservation, before))
            throw new InvalidOperationException("Cette réservation a été modifiée entre-temps. Actualisez la liste.");
        return reservation;
    }

    // Règle automatique (appelée par le timer de MainView)
    public void RunAutomaticRules()
    {
        foreach (var r in reservations.ApplyAutomaticRules())
            notifications.Add(Notification.For(r.StudentId,
                $"⚠ Réservation expirée : place {r.PlaceNumber} le {r.Date:dd/MM/yyyy} à {r.Start} (aucune entrée dans le délai)."));
        foreach (var r in reservations.CloseMissingExits())
            notifications.Add(Notification.For(r.StudentId,
                $"⚠ Sortie non scannée : place {r.PlaceNumber} le {r.Date:dd/MM/yyyy}. La réservation a été clôturée."));
    }
}
