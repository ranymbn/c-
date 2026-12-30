namespace BibliothequeITBS.Models;

/// <summary>QR Code affiché à l'entrée ou à la sortie de la bibliothèque (un seul code valable par type).</summary>
public sealed class AccessCode
{
    public const string Entry = "ENTREE";
    public const string Exit = "SORTIE";

    public string Type { get; set; } = Entry;
    public string Code { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsExit => Type == Exit;

    /// <summary>Texte contenu dans le QR Code.</summary>
    public string Content => $"ITBS|{Type}|{Code}";

    public static AccessCode Create(string type)
    {
        if (type is not (Entry or Exit)) throw new InvalidOperationException("Type de QR Code invalide.");
        return new AccessCode { Type = type, Code = Guid.NewGuid().ToString("N"), CreatedAt = DateTime.Now };
    }
}
