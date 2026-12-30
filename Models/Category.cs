using System.Text.RegularExpressions;

namespace BibliothequeITBS.Models;

public sealed class Category
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public int BookCount { get; set; }          // lecture seule : rempli par le repository

    public void Normalize() => Name = Regex.Replace((Name ?? "").Trim(), @"\s+", " ");

    public void Validate()
    {
        if (Name.Length == 0) throw new InvalidOperationException("Saisissez un nom de catégorie.");
        if (Name.Length > 50) throw new InvalidOperationException("Le nom ne doit pas dépasser 50 caractères.");
    }
}