using BibliothequeITBS.Models;
using System.Data;

namespace BibliothequeITBS.Data;

public sealed class CategoryRepository
{
    public List<Category> GetAll() =>
        Db.Query("SELECT Id, Nom FROM Categorie ORDER BY Nom").Rows.Cast<DataRow>()
          .Select(r => new Category { Id = Convert.ToInt64(r["Id"]), Name = r["Nom"].ToString()! }).ToList();

    public List<Category> GetAllWithCount() => Db.Query("""
        SELECT c.Id, c.Nom, COUNT(l.Id) AS Livres
        FROM Categorie c LEFT JOIN Livre l ON l.CategorieId=c.Id
        GROUP BY c.Id, c.Nom ORDER BY c.Nom
        """).Rows.Cast<DataRow>()
        .Select(r => new Category
        {
            Id = Convert.ToInt64(r["Id"]),
            Name = r["Nom"].ToString()!,
            BookCount = Convert.ToInt32(r["Livres"])
        }).ToList();

    public bool NameExists(string name, long excludeId) =>
        Convert.ToInt64(Db.Scalar("SELECT COUNT(*) FROM Categorie WHERE Nom=$n COLLATE NOCASE AND Id<>$id",
            ("$n", name), ("$id", excludeId)) ?? 0) > 0;

    public void Add(Category c) => Db.Execute("INSERT INTO Categorie(Nom) VALUES($n)", ("$n", c.Name));

    public bool Update(Category c) =>
        Db.Execute("UPDATE Categorie SET Nom=$n WHERE Id=$id", ("$n", c.Name), ("$id", c.Id)) > 0;

    /// <summary>Supprime la catégorie seulement si elle ne contient aucun livre.</summary>
    public bool DeleteIfEmpty(long id) => Db.Execute("""
        DELETE FROM Categorie WHERE Id=$id
        AND NOT EXISTS (SELECT 1 FROM Livre WHERE CategorieId=$id)
        """, ("$id", id)) > 0;
}