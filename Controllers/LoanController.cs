using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class LoanController
{
    private readonly LoanRepository loans = new();
    private readonly BookRepository books = new();
    private readonly UserRepository users = new();
    private readonly NotificationRepository notifications = new();

    // ---------- Consultation ----------

    public List<Loan> GetLoans(AppUser user, string status = "") =>
        loans.Search(user.IsLibrarian ? null : user.Id, status);

    public List<Book> GetBooksForLoan() => books.GetAllForLoan();

    public AppUser? FindStudent(string key) => users.FindStudent(key);

    // ---------- Disponibilité sur une période ----------

    /// <summary>Vérifie si le livre peut être emprunté sur la période. Sert à l'écran ET à la création.</summary>
    public (bool Ok, string Message) CheckAvailability(long studentId, long bookId, DateTime pickup, int days)
    {
        var start = pickup.Date;
        var end = start.AddDays(days);
        if (days < 1) return (false, "La durée doit être d'au moins 1 jour.");
        if (start < DateTime.Today) return (false, "La date de récupération ne peut pas être dans le passé.");

        var book = books.GetById(bookId);
        if (book is null) return (false, "Ce livre n'existe plus.");
        if (book.IsWithdrawn) return (false, "Ce livre est temporairement retiré du prêt par la bibliothèque.");
        if (loans.StudentHasActiveLoan(studentId, bookId)) return (false, "Cet étudiant a déjà un emprunt actif pour ce livre.");

        var periods = loans.GetActiveForBook(bookId);
        int Used(DateTime d) => periods.Count(p => p.Blocks(d));

        int minFree = int.MaxValue;
        for (var d = start; d <= end; d = d.AddDays(1))        // on vérifie chaque jour de la période
        {
            var free = book.Copies - Used(d);
            if (free <= 0)
            {
                for (var e = d.AddDays(1); e <= d.AddDays(120); e = e.AddDays(1))
                    if (book.Copies - Used(e) > 0)
                        return (false, $"Aucun exemplaire libre le {d:dd/MM/yyyy}. Prochaine disponibilité possible à partir du {e:dd/MM/yyyy}.");
                return (false, $"Aucun exemplaire libre le {d:dd/MM/yyyy} et aucune disponibilité prévue prochainement.");
            }
            minFree = Math.Min(minFree, free);
        }
        return (true, $"Disponible sur toute la période ({minFree} exemplaire(s) libre(s)).");
    }

    /// <summary>Périodes (dans les 90 prochains jours) où tous les exemplaires sont pris.</summary>
    public List<(DateTime From, DateTime To)> GetFullPeriods(long bookId, int horizonDays = 90)
    {
        var total = books.GetById(bookId)?.Copies ?? 0;
        var periods = loans.GetActiveForBook(bookId);

        var result = new List<(DateTime From, DateTime To)>();
        DateTime? runStart = null;
        var today = DateTime.Today;
        for (var d = today; d <= today.AddDays(horizonDays); d = d.AddDays(1))
        {
            var full = periods.Count(p => p.Blocks(d)) >= total;
            if (full && runStart is null) runStart = d;
            if (!full && runStart is not null) { result.Add((runStart.Value, d.AddDays(-1))); runStart = null; }
        }
        if (runStart is not null) result.Add((runStart.Value, today.AddDays(horizonDays)));
        return result;
    }

    // ---------- Création d'un emprunt ----------

    private void CreateLoan(long studentId, long bookId, DateTime pickup, int days, bool handedOverNow)
    {
        var check = CheckAvailability(studentId, bookId, pickup, days);
        if (!check.Ok) throw new InvalidOperationException(check.Message);

        var book = books.GetById(bookId)!;
        var loan = Loan.Create(studentId, bookId, pickup, days, handedOverNow);   // instancie + valide
        loans.Insert(loan);

        if (!handedOverNow) notifications.NotifyStaff("Nouvelle demande d'emprunt à traiter.");
        Notify(studentId, handedOverNow
            ? $"Vous avez emprunté « {book.Title} ». Retour prévu le {loan.DueDate:dd/MM/yyyy}."
            : $"Demande enregistrée : « {book.Title} » à récupérer le {loan.PickupDate:dd/MM/yyyy}, retour prévu le {loan.DueDate:dd/MM/yyyy}. Passez à la bibliothèque dans les 24 h suivant cette date.");
    }

    // Étudiant : sa propre demande (statut « En attente »)
    public void RequestLoan(AppUser user, long bookId, DateTime pickup, int days)
    {
        if (user.IsLibrarian)
            throw new InvalidOperationException("Utilisez « Nouvel emprunt » pour enregistrer un emprunt au nom d'un étudiant.");
        CreateLoan(user.Id, bookId, pickup, days, false);
    }

    // Bibliothécaire : emprunt au nom d'un étudiant (immédiat si le livre est remis tout de suite)
    public void RequestLoanForStudent(AppUser librarian, string studentKey, long bookId, DateTime pickup, int days, bool handedOverNow)
    {
        librarian.RequireLibrarian();
        var student = users.FindStudent(studentKey)
            ?? throw new InvalidOperationException("Aucun étudiant trouvé avec ces coordonnées (matricule, identifiant ou e-mail).");
        CreateLoan(student.Id, bookId, handedOverNow ? DateTime.Today : pickup, days, handedOverNow);
    }

    // ---------- Changements d'état (la règle est dans Loan, l'enregistrement ici) ----------

    private Loan Change(long id, Action<Loan> transition)
    {
        RunAutomaticRules();
        var loan = loans.GetById(id) ?? throw new InvalidOperationException("Cet emprunt n'existe plus.");
        var before = loan.Status;
        transition(loan);
        if (!loans.UpdateStatus(loan, before))
            throw new InvalidOperationException("Cet emprunt a été modifié entre-temps. Actualisez la liste.");
        return loan;
    }

    // Libre-service : l'étudiant déclare lui-même le retrait et le retour
    public void SetInProgress(long id, AppUser user) => Change(id, l =>
    {
        EnsureOwnerOrLibrarian(l, user);
        if (!user.IsLibrarian && l.PickupDate.Date > DateTime.Today)
            throw new InvalidOperationException($"Le retrait est possible à partir du {l.PickupDate:dd/MM/yyyy}.");
        l.Accept();
    });

    public void ReturnBook(long id, AppUser user) => Change(id, l =>
    {
        EnsureOwnerOrLibrarian(l, user);
        l.Return(DateTime.Now);
    });

    private static void EnsureOwnerOrLibrarian(Loan loan, AppUser user)
    {
        if (!user.IsLibrarian && loan.StudentId != user.Id)
            throw new InvalidOperationException("Cet emprunt ne vous appartient pas.");
    }

    // L'étudiant annule sa propre demande ; le bibliothécaire peut annuler toute demande et l'étudiant est prévenu
    public void Cancel(long id, AppUser user)
    {
        var loan = Change(id, l => { EnsureOwnerOrLibrarian(l, user); l.Cancel(); });
        if (user.IsLibrarian)
            Notify(loan.StudentId, $"⚠ Demande annulée par la bibliothèque : « {loan.BookTitle} ».");
    }

    // ---------- Règles automatiques ----------

    public void RunAutomaticRules()
    {
        foreach (var l in loans.ApplyAutomaticRules())
            Notify(l.StudentId, l.Status == LoanStatus.Late
                ? $"⚠ Retard : « {l.BookTitle} » devait être rendu le {l.DueDate:dd/MM/yyyy}."
                : $"⚠ Demande annulée : « {l.BookTitle} » n'a pas été récupéré à temps.");
    }

    private void Notify(long userId, string message) => notifications.Add(Notification.For(userId, message));
}