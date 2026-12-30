using BibliothequeITBS.Models;
using System.Data;
using System.Globalization;

namespace BibliothequeITBS.Data;

public sealed class NotificationRepository
{
    public void Add(Notification n) =>
        Db.Execute("INSERT INTO Notification(UtilisateurId,Message,DateEnvoi) VALUES($u,$m,$d)",
            ("$u", n.UserId), ("$m", n.Message), ("$d", n.SentAt.ToString("s")));

    public List<Notification> GetForUser(long userId) => Db.Query("""
        SELECT Id, UtilisateurId, Message, DateEnvoi, Lu
        FROM Notification WHERE UtilisateurId=$u ORDER BY DateEnvoi DESC
        """, ("$u", userId)).Rows.Cast<DataRow>().Select(r => new Notification
        {
            Id = Convert.ToInt64(r["Id"]),
            UserId = Convert.ToInt64(r["UtilisateurId"]),
            Message = r["Message"].ToString()!,
            SentAt = DateTime.Parse(r["DateEnvoi"].ToString()!, CultureInfo.InvariantCulture),
            IsRead = Convert.ToInt32(r["Lu"]) == 1
        }).ToList();

    public void MarkRead(long id) => Db.Execute("UPDATE Notification SET Lu=1 WHERE Id=$id", ("$id", id));

    public void NotifyStaff(string message) => Db.Execute(
        "INSERT INTO Notification(UtilisateurId,Message,DateEnvoi) SELECT Id,$m,$d FROM Utilisateur WHERE Role=$r",
        ("$m", message), ("$d", DateTime.Now.ToString("s")), ("$r", Roles.Librarian));

    public void Broadcast(string message) => Db.Execute(
        "INSERT INTO Notification(UtilisateurId,Message,DateEnvoi) SELECT Id,$m,$d FROM Utilisateur WHERE Role=$r",
        ("$m", message), ("$d", DateTime.Now.ToString("s")), ("$r", Roles.Student));

    public void Delete(long id, long userId) =>
        Db.Execute("DELETE FROM Notification WHERE Id=$id AND UtilisateurId=$u", ("$id", id), ("$u", userId));

    public void MarkAllRead(long userId) =>
        Db.Execute("UPDATE Notification SET Lu=1 WHERE UtilisateurId=$u", ("$u", userId));
}
