namespace BibliothequeITBS.Models;

public sealed class Notification
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Message { get; set; } = "";
    public DateTime SentAt { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }

    public string StateLabel => IsRead ? "Lue" : "Non lue";

    public static Notification For(long userId, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new InvalidOperationException("Une notification doit contenir un message.");
        return new Notification { UserId = userId, Message = message.Trim(), SentAt = DateTime.Now };
    }
}
