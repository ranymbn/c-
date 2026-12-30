using BibliothequeITBS.Models;
using System.Data;
using System.Globalization;

namespace BibliothequeITBS.Data;

public sealed class LoanRepository
{
    private const string SelectSql = """
        SELECT e.Id, e.EtudiantId, u.Nom AS EtudiantNom, COALESCE(u.Matricule,'') AS Matricule,
               e.LivreId, l.Titre AS LivreTitre, e.DateDemande, e.DateRecupPrevue, e.DureeJours,
               e.DateRetourPrevue, e.DateRetourEffective, e.Statut
        FROM Emprunt e JOIN Utilisateur u ON u.Id=e.EtudiantId JOIN Livre l ON l.Id=e.LivreId
        """;

    private static DateTime ParseDate(object value) =>
        DateTime.Parse(value.ToString()!, CultureInfo.InvariantCulture);

    private static Loan Map(DataRow r) => new()
    {
        Id = Convert.ToInt64(r["Id"]),
        StudentId = Convert.ToInt64(r["EtudiantId"]),
        StudentName = r["EtudiantNom"].ToString()!,
        StudentMatricule = r["Matricule"].ToString()!,
        BookId = Convert.ToInt64(r["LivreId"]),
        BookTitle = r["LivreTitre"].ToString()!,
        RequestDate = ParseDate(r["DateDemande"]),
        PickupDate = ParseDate(r["DateRecupPrevue"]),
        Days = Convert.ToInt32(r["DureeJours"]),
        DueDate = ParseDate(r["DateRetourPrevue"]),
        ReturnedDate = r["DateRetourEffective"] is DBNull ? null : ParseDate(r["DateRetourEffective"]),
        Status = r["Statut"].ToString()!
    };

    /// <param name="studentId">null = tous les étudiants (vue du bibliothécaire)</param>
    public List<Loan> Search(long? studentId, string status) => Db.Query($"""
        {SelectSql}
        WHERE ($uid IS NULL OR e.EtudiantId=$uid) AND ($status='' OR e.Statut=$status)
        ORDER BY e.Id DESC
        """, ("$uid", studentId), ("$status", status ?? "")).Rows.Cast<DataRow>().Select(Map).ToList();

    public Loan? GetById(long id)
    {
        var table = Db.Query($"{SelectSql} WHERE e.Id=$id", ("$id", id));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    /// <summary>Emprunts qui immobilisent ou immobiliseront un exemplaire de ce livre.</summary>
    public List<Loan> GetActiveForBook(long bookId) => Db.Query($"""
        {SelectSql}
        WHERE e.LivreId=$id AND e.Statut IN ('En attente','En cours','En retard')
        """, ("$id", bookId)).Rows.Cast<DataRow>().Select(Map).ToList();

    public bool StudentHasActiveLoan(long studentId, long bookId) =>
        Convert.ToInt32(Db.Scalar("""
            SELECT COUNT(*) FROM Emprunt
            WHERE EtudiantId=$u AND LivreId=$id AND Statut IN ('En attente','En cours','En retard')
            """, ("$u", studentId), ("$id", bookId)) ?? 0) > 0;

    public void Insert(Loan loan) => Db.Execute("""
        INSERT INTO Emprunt(EtudiantId,LivreId,DateDemande,DateRecupPrevue,DureeJours,DateRetourPrevue,Statut)
        VALUES($u,$l,$now,$rec,$d,$ret,$st)
        """, ("$u", loan.StudentId), ("$l", loan.BookId), ("$now", loan.RequestDate.ToString("s")),
             ("$rec", loan.PickupDate.ToString("s")), ("$d", loan.Days),
             ("$ret", loan.DueDate.ToString("s")), ("$st", loan.Status));

    /// <summary>Enregistre le nouvel état, seulement si l'emprunt est toujours dans l'état précédent.</summary>
    public bool UpdateStatus(Loan loan, string previousStatus) => Db.Execute("""
        UPDATE Emprunt SET Statut=$s, DateRetourEffective=$r WHERE Id=$id AND Statut=$old
        """, ("$s", loan.Status), ("$r", loan.ReturnedDate?.ToString("s")), ("$id", loan.Id), ("$old", previousStatus)) > 0;

    /// <summary>Applique les règles et retourne les emprunts qui viennent de changer d'état.</summary>
    public List<Loan> ApplyAutomaticRules()
    {
        List<Loan> Apply(string condition, string newStatus) => Db.Query($"{SelectSql} WHERE {condition}")
            .Rows.Cast<DataRow>().Select(Map).ToList()
            .Where(l =>
            {
                var before = l.Status;
                l.Status = newStatus;
                return UpdateStatus(l, before);
            }).ToList();

        var changed = Apply("e.Statut='En attente' AND datetime('now','localtime') > datetime(e.DateRecupPrevue,'+24 hours')", LoanStatus.Cancelled);
        // en retard seulement après la fin du jour de retour
        changed.AddRange(Apply("e.Statut='En cours' AND date('now','localtime') > date(e.DateRetourPrevue)", LoanStatus.Late));
        return changed;
    }
}