using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class DashboardController
{
    private readonly StatisticsRepository stats = new();

    public Dictionary<string, long> GetStatistics(AppUser user) => new()
    {
        ["Livres au catalogue"] = stats.CountBooks(),
        ["Emprunts actifs"] = stats.CountActiveLoans(),
        ["Réservations à venir"] = stats.CountUpcomingReservations(),
        ["Étudiants présents"] = stats.CountPresentStudents()
    };
}
