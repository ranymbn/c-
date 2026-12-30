using BibliothequeITBS.Models;
using System.Data;
using System.Globalization;
using System.Text;

namespace BibliothequeITBS.Data;

public sealed class BookRepository
{
    // Un exemplaire est pris AUJOURD'HUI s'il est sorti, ou réservé sur une période qui inclut aujourd'hui
    private const string BlockingNowSql =
        "(e.Statut IN ('En cours','En retard') OR (e.Statut='En attente' " +
        "AND date(e.DateRecupPrevue) <= date('now','localtime') AND date(e.DateRetourPrevue) >= date('now','localtime')))";
    private const string BlockingCountSql =
        "(SELECT COUNT(*) FROM Emprunt e WHERE e.LivreId=l.Id AND " + BlockingNowSql + ")";
    private const string AllActiveSql =
        "(SELECT COUNT(*) FROM Emprunt e WHERE e.LivreId=l.Id AND e.Statut IN ('En attente','En cours','En retard'))";
    private const string AvailableSql =
        "(CASE WHEN l.Disponible=0 THEN 0 ELSE MAX(0, l.NbExemplaires - " + BlockingCountSql + ") END)";

    private static readonly string SelectSql = $"""
        SELECT l.Id, l.Titre, l.Auteur, l.ISBN, l.NbExemplaires, l.CategorieId, l.Disponible,
               c.Nom AS CategorieNom,
               {AvailableSql} AS Disponibles,
               {AllActiveSql} AS ActiveLoans,
               (SELECT MIN(date(e.DateRetourPrevue)) FROM Emprunt e
                 WHERE e.LivreId=l.Id AND {BlockingNowSql}) AS ProchainRetour
        FROM Livre l JOIN Categorie c ON c.Id=l.CategorieId
        """;

    private static Book Map(DataRow r) => new()
    {
        Id = Convert.ToInt64(r["Id"]),
        Title = r["Titre"].ToString()!,
        Author = r["Auteur"].ToString()!,
        Isbn = r["ISBN"].ToString() ?? "",
        Copies = Convert.ToInt32(r["NbExemplaires"]),
        CategoryId = Convert.ToInt64(r["CategorieId"]),
        IsActive = Convert.ToInt32(r["Disponible"]) == 1,
        CategoryName = r["CategorieNom"].ToString()!,
        AvailableCopies = Convert.ToInt32(r["Disponibles"]),
        ActiveLoans = Convert.ToInt32(r["ActiveLoans"]),
        NextReturn = r["ProchainRetour"] is DBNull ? null : DateTime.Parse(r["ProchainRetour"].ToString()!, CultureInfo.InvariantCulture)
    };

    private static (string Where, List<(string, object?)> Params) Filter(string keyword, long categoryId, bool onlyAvailable)
    {
        var ps = new List<(string, object?)>();
        var where = new StringBuilder("1=1");
        var words = (keyword ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < words.Length; i++)
        {
            where.Append($" AND (l.Titre LIKE $w{i} OR l.Auteur LIKE $w{i} OR l.ISBN LIKE $w{i} OR c.Nom LIKE $w{i})");
            ps.Add(($"$w{i}", "%" + words[i] + "%"));
        }
        if (categoryId > 0)
        {
            where.Append(" AND l.CategorieId=$cat");
            ps.Add(("$cat", categoryId));
        }
        if (onlyAvailable) where.Append($" AND {AvailableSql} > 0");
        return (where.ToString(), ps);
    }

    public int Count(string keyword, long categoryId, bool onlyAvailable)
    {
        var (where, ps) = Filter(keyword, categoryId, onlyAvailable);
        return Convert.ToInt32(Db.Scalar(
            $"SELECT COUNT(*) FROM Livre l JOIN Categorie c ON c.Id=l.CategorieId WHERE {where}", ps.ToArray()) ?? 0);
    }

    public List<Book> Search(string keyword, long categoryId, int page, int pageSize, bool onlyAvailable)
    {
        var (where, ps) = Filter(keyword, categoryId, onlyAvailable);
        ps.Add(("$limit", pageSize));
        ps.Add(("$offset", (Math.Max(page, 1) - 1) * pageSize));
        return Db.Query($"{SelectSql} WHERE {where} ORDER BY c.Nom, l.Titre, l.Id LIMIT $limit OFFSET $offset", ps.ToArray())
                 .Rows.Cast<DataRow>().Select(Map).ToList();
    }

    public Book? GetById(long id)
    {
        var table = Db.Query($"{SelectSql} WHERE l.Id=$id", ("$id", id));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public List<Book> GetAllForLoan() =>
        Db.Query($"{SelectSql} ORDER BY l.Titre").Rows.Cast<DataRow>().Select(Map).ToList();

    public void Insert(Book b) => Db.Execute("""
        INSERT INTO Livre(Titre,Auteur,ISBN,NbExemplaires,CategorieId,Disponible) VALUES($t,$a,$i,$n,$c,$d)
        """, ("$t", b.Title), ("$a", b.Author), ("$i", b.Isbn), ("$n", b.Copies),
             ("$c", b.CategoryId), ("$d", b.IsActive ? 1 : 0));

    public bool Update(Book b) => Db.Execute("""
        UPDATE Livre SET Titre=$t,Auteur=$a,ISBN=$i,NbExemplaires=$n,CategorieId=$c,Disponible=$d WHERE Id=$id
        """, ("$t", b.Title), ("$a", b.Author), ("$i", b.Isbn), ("$n", b.Copies),
             ("$c", b.CategoryId), ("$d", b.IsActive ? 1 : 0), ("$id", b.Id)) > 0;

    public bool SetActive(long id, bool active) =>
        Db.Execute("UPDATE Livre SET Disponible=$d WHERE Id=$id", ("$d", active ? 1 : 0), ("$id", id)) > 0;

    public bool Delete(long id) => Db.Execute("DELETE FROM Livre WHERE Id=$id", ("$id", id)) > 0;

    /// <summary>Nombre total d'emprunts (tous statuts) : sert à interdire la suppression d'un livre avec historique.</summary>
    public int CountAllLoans(long bookId) =>
        Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM Emprunt WHERE LivreId=$id", ("$id", bookId)) ?? 0);
}