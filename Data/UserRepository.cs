using BibliothequeITBS.Models;
using System.Data;

namespace BibliothequeITBS.Data;

public sealed class UserRepository
{
    private const string Columns =
        "Id, Identifiant, Nom, Role, COALESCE(Matricule,'') AS Matricule, COALESCE(Email,'') AS Email, COALESCE(Service,'') AS Service";

    private static AppUser Map(DataRow r) => new()
    {
        Id = Convert.ToInt64(r["Id"]),
        Identifiant = r["Identifiant"].ToString()!,
        Nom = r["Nom"].ToString()!,
        Role = r["Role"].ToString()!,
        Matricule = r["Matricule"].ToString()!,
        Email = r["Email"].ToString()!,
        Service = r["Service"].ToString()!
    };

    public AppUser? FindByCredentials(string username, string passwordHash)
    {
        var table = Db.Query($"SELECT {Columns} FROM Utilisateur WHERE Identifiant=$u COLLATE NOCASE AND MotDePasseHash=$p",
            ("$u", (username ?? "").Trim()), ("$p", passwordHash));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    /// <summary>Retrouve un étudiant par matricule, identifiant ou e-mail (exact, sans tenir compte de la casse).</summary>
    public AppUser? FindStudent(string key)
    {
        key = (key ?? "").Trim();
        if (key.Length == 0) return null;
        var table = Db.Query($"""
            SELECT {Columns} FROM Utilisateur
            WHERE Role=$role
              AND (Matricule=$k COLLATE NOCASE OR Identifiant=$k COLLATE NOCASE OR Email=$k COLLATE NOCASE)
            LIMIT 1
            """, ("$role", Roles.Student), ("$k", key));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public bool UsernameExists(string value) => Exists("Identifiant", value);
    public bool MatriculeExists(string value) => Exists("Matricule", value);
    public bool EmailExists(string value) => Exists("Email", value);

    // 'column' ne reçoit que des constantes écrites ci-dessus
    private static bool Exists(string column, string value) =>
        Convert.ToInt64(Db.Scalar($"SELECT COUNT(*) FROM Utilisateur WHERE {column}=$v COLLATE NOCASE", ("$v", value)) ?? 0) > 0;

    public void Add(AppUser user) => Db.Execute("""
        INSERT INTO Utilisateur(Identifiant,MotDePasseHash,Nom,Role,Matricule,Email)
        VALUES($u,$p,$n,$r,$m,$e)
        """, ("$u", user.Identifiant), ("$p", user.PasswordHash), ("$n", user.Nom),
             ("$r", user.Role), ("$m", user.Matricule), ("$e", user.Email));
}