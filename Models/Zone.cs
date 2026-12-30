using System.Text.RegularExpressions;

namespace BibliothequeITBS.Models;

public static class ZoneTypes
{
    public static readonly string[] All = { "Lecture", "Travail individuel", "Travail en groupe", "Ordinateurs" };
}

public sealed class Zone
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = ZoneTypes.All[0];

    public void Normalize() => Name = Regex.Replace((Name ?? "").Trim(), @"\s+", " ");

    public void Validate()
    {
        if (Name.Length == 0) throw new InvalidOperationException("Saisissez le nom de la zone.");
        if (Name.Length > 60) throw new InvalidOperationException("Le nom de la zone ne doit pas dépasser 60 caractères.");
        if (!ZoneTypes.All.Contains(Type)) throw new InvalidOperationException("Type de zone invalide.");
    }
}
