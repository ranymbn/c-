namespace BibliothequeITBS.Models;

public sealed class Place
{
    public long Id { get; set; }
    public string Number { get; set; } = "";
    public long ZoneId { get; set; }
    public bool IsActive { get; set; } = true;

    // Lecture seule (remplies par SpaceRepository)
    public string ZoneName { get; set; } = "";
    public string ZoneType { get; set; } = "";

    public string Label => $"{Number} — {ZoneName}";
    public string StateLabel => IsActive ? "Active" : "Désactivée";

    public void Normalize() => Number = (Number ?? "").Trim();

    public void Validate()
    {
        if (Number.Length == 0) throw new InvalidOperationException("Saisissez le numéro de place.");
        if (Number.Length > 20) throw new InvalidOperationException("Le numéro de place ne doit pas dépasser 20 caractères.");
        if (ZoneId <= 0) throw new InvalidOperationException("Choisissez une zone.");
    }

    public void Toggle() => IsActive = !IsActive;
}
