namespace BibliothequeITBS.Data;

/// <summary>Compteurs du tableau de bord.</summary>
public sealed class StatisticsRepository
{
    public long CountBooks() => Db.Count("SELECT COUNT(*) FROM Livre");
    public long CountActiveLoans() => Db.Count("SELECT COUNT(*) FROM Emprunt WHERE Statut IN ('En attente','En cours','En retard')");
    public long CountUpcomingReservations() => Db.Count("SELECT COUNT(*) FROM Reservation WHERE Statut IN ('En attente','Confirmée')");
    public long CountPresentStudents() => Db.Count("SELECT COUNT(*) FROM Reservation WHERE Statut='Présent'");
}
