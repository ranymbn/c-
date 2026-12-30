using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class NotificationController
{
    private readonly NotificationRepository notifications = new();

    public List<Notification> GetNotifications(AppUser user) => notifications.GetForUser(user.Id);

    public void MarkAllRead(AppUser user) => notifications.MarkAllRead(user.Id);

    public int UnreadCount(AppUser user) => notifications.GetForUser(user.Id).Count(n => !n.IsRead);

    public void MarkRead(AppUser user, long id)
    {
        if (notifications.GetForUser(user.Id).Any(n => n.Id == id)) notifications.MarkRead(id);
    }

    public void Delete(AppUser user, long id) => notifications.Delete(id, user.Id);

    public void Broadcast(AppUser user, string message)
    {
        if (!user.IsLibrarian) throw new InvalidOperationException("Action réservée au bibliothécaire.");
        if (string.IsNullOrWhiteSpace(message)) throw new InvalidOperationException("Écrivez un message.");
        notifications.Broadcast("📢 " + message.Trim());
    }

    /// <summary>Alertes (⚠) non lues : retournées une seule fois, puis marquées comme lues.</summary>
    public List<string> TakeAlerts(AppUser user)
    {
        var alerts = notifications.GetForUser(user.Id).Where(n => !n.IsRead && n.Message.StartsWith("⚠")).ToList();
        alerts.ForEach(n => notifications.MarkRead(n.Id));
        return alerts.Select(n => n.Message).ToList();
    }
}
