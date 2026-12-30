using BibliothequeITBS.Models;
using System.Data;
using System.Globalization;

namespace BibliothequeITBS.Data;

public sealed class ReservationRepository
{
    private const string SelectSql = """
        SELECT r.Id, r.EtudiantId, u.Nom AS EtudiantNom, r.PlaceId, p.Numero AS PlaceNumero, z.Nom AS ZoneNom,
               r.DateReservation, r.Debut, r.Fin, r.Statut, r.QrEntree, r.QrSortie,
               r.HeureEntree, r.HeureSortie
        FROM Reservation r JOIN Utilisateur u ON u.Id=r.EtudiantId
        JOIN Place p ON p.Id=r.PlaceId JOIN Zone z ON z.Id=p.ZoneId
        """;

    private static Reservation Map(DataRow r) => new()
    {
        Id = Convert.ToInt64(r["Id"]),
        StudentId = Convert.ToInt64(r["EtudiantId"]),
        StudentName = r["EtudiantNom"].ToString()!,
        PlaceId = Convert.ToInt64(r["PlaceId"]),
        PlaceNumber = r["PlaceNumero"].ToString()!,
        ZoneName = r["ZoneNom"].ToString()!,
        Date = DateTime.Parse(r["DateReservation"].ToString()!, CultureInfo.InvariantCulture),
        Start = r["Debut"].ToString()!,
        End = r["Fin"].ToString()!,
        Status = r["Statut"].ToString()!,
        QrEntry = r["QrEntree"].ToString()!,
        QrExit = r["QrSortie"].ToString()!,
        EnteredAt = r["HeureEntree"] is DBNull ? null : DateTime.Parse(r["HeureEntree"].ToString()!, CultureInfo.InvariantCulture),
        ExitedAt = r["HeureSortie"] is DBNull ? null : DateTime.Parse(r["HeureSortie"].ToString()!, CultureInfo.InvariantCulture)
    };

    /// <param name="studentId">null = toutes les réservations (vue du bibliothécaire)</param>
    public List<Reservation> Search(long? studentId) => Db.Query($"""
        {SelectSql}
        WHERE ($uid IS NULL OR r.EtudiantId=$uid)
        ORDER BY r.DateReservation DESC, r.Debut
        """, ("$uid", studentId)).Rows.Cast<DataRow>().Select(Map).ToList();

    public Reservation? GetById(long id)
    {
        var table = Db.Query($"{SelectSql} WHERE r.Id=$id", ("$id", id));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    /// <summary>Nombre de réservations actives qui chevauchent ce créneau (même place OU même étudiant).</summary>
    public int CountConflicts(Reservation r) => Convert.ToInt32(Db.Scalar("""
        SELECT COUNT(*) FROM Reservation
        WHERE DateReservation=$day AND Statut IN ('En attente','Confirmée','Présent')
        AND (PlaceId=$place OR EtudiantId=$uid)
        AND NOT (Fin <= $start OR Debut >= $end)
        """, ("$day", r.Date.ToString("yyyy-MM-dd")), ("$place", r.PlaceId), ("$uid", r.StudentId),
             ("$start", r.Start), ("$end", r.End)) ?? 0);

    /// <summary>Places prises sur un créneau : identifiant de la place et de l'étudiant.</summary>
    public List<(long PlaceId, long StudentId)> GetTakenPlaces(DateTime date, string start, string end) => Db.Query("""
        SELECT PlaceId, EtudiantId FROM Reservation
        WHERE DateReservation=$day AND Statut IN ('En attente','Confirmée','Présent')
        AND NOT (Fin <= $start OR Debut >= $end)
        """, ("$day", date.ToString("yyyy-MM-dd")), ("$start", start), ("$end", end))
        .Rows.Cast<DataRow>()
        .Select(r => (Convert.ToInt64(r["PlaceId"]), Convert.ToInt64(r["EtudiantId"]))).ToList();

    /// <summary>Enregistre la réservation seulement si le créneau est toujours libre. La vérification et l'ajout se font
    /// dans la même requête : deux demandes simultanées ne créent donc qu'une seule réservation.</summary>
    public bool TryInsert(Reservation r) => Db.Execute("""
        INSERT INTO Reservation(EtudiantId,PlaceId,DateReservation,Debut,Fin,Statut,QrEntree,QrSortie)
        SELECT $u,$p,$d,$s,$f,$st,$qi,$qo
        WHERE NOT EXISTS (
          SELECT 1 FROM Reservation
          WHERE DateReservation=$d AND Statut IN ('En attente','Confirmée','Présent')
          AND (PlaceId=$p OR EtudiantId=$u)
          AND NOT (Fin <= $s OR Debut >= $f))
        """, ("$u", r.StudentId), ("$p", r.PlaceId), ("$d", r.Date.ToString("yyyy-MM-dd")),
             ("$s", r.Start), ("$f", r.End), ("$st", r.Status), ("$qi", r.QrEntry), ("$qo", r.QrExit)) > 0;

    /// <summary>Enregistre le nouvel état, seulement si la réservation est toujours dans l'état précédent.</summary>
    public bool UpdateStatus(Reservation r, string previousStatus) =>
        Db.Execute("UPDATE Reservation SET Statut=$s WHERE Id=$id AND Statut=$old",
            ("$s", r.Status), ("$id", r.Id), ("$old", previousStatus)) > 0;

    public Reservation? GetByCode(string code)
    {
        var table = Db.Query($"{SelectSql} WHERE r.QrEntree=$q OR r.QrSortie=$q", ("$q", code));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public void LogAccess(long reservationId, bool exit, string result)
    {
        var now = DateTime.Now.ToString("s");
        Db.Execute("INSERT INTO AccesLog(ReservationId,Type,Horodatage,Resultat) VALUES($r,$t,$h,$res)",
            ("$r", reservationId), ("$t", exit ? "Sortie" : "Entrée"), ("$h", now), ("$res", result));
        if (result == "Accepté")
            Db.Execute($"UPDATE Reservation SET {(exit ? "HeureSortie" : "HeureEntree")}=$h WHERE Id=$r",
                ("$h", now), ("$r", reservationId));
    }

    /// <summary>Clôture les présences sans scan de sortie, 15 minutes après la fin.</summary>
    public List<Reservation> CloseMissingExits()
    {
        var forgotten = Db.Query($"""
            {SelectSql}
            WHERE r.Statut='Présent'
            AND datetime('now','localtime') > datetime(r.DateReservation || ' ' || r.Fin,'+15 minutes')
            """).Rows.Cast<DataRow>().Select(Map).ToList();

        return forgotten.Where(r => Db.Execute(
            "UPDATE Reservation SET Statut='Terminée' WHERE Id=$id AND Statut='Présent'", ("$id", r.Id)) > 0).ToList();
    }

    /// <summary>Règles automatiques. Retourne les réservations qui viennent d'expirer, pour prévenir les étudiants.</summary>
    public List<Reservation> ApplyAutomaticRules()
    {
        // Expire : pas d'entrée 30 minutes après le début (ou créneau terminé)
        var overdue = Db.Query($"""
            {SelectSql}
            WHERE r.Statut IN ('En attente','Confirmée')
            AND datetime('now','localtime') > min(datetime(r.DateReservation || ' ' || r.Debut,'+30 minutes'),
                                                  datetime(r.DateReservation || ' ' || r.Fin))
            """).Rows.Cast<DataRow>().Select(Map).ToList();

        var expired = overdue.Where(r => Db.Execute(
            "UPDATE Reservation SET Statut='Expirée' WHERE Id=$id AND Statut=$old",
            ("$id", r.Id), ("$old", r.Status)) > 0).ToList();

        // Les anciennes demandes encore « En attente » sont confirmées toutes seules
        Db.Execute("UPDATE Reservation SET Statut='Confirmée' WHERE Statut='En attente'");
        return expired;
    }
}
