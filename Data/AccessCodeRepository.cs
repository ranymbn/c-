using BibliothequeITBS.Models;
using System.Data;
using System.Globalization;

namespace BibliothequeITBS.Data;

public sealed class AccessCodeRepository
{
    private static AccessCode Map(DataRow r) => new()
    {
        Type = r["Type"].ToString()!,
        Code = r["Code"].ToString()!,
        CreatedAt = DateTime.Parse(r["DateCreation"].ToString()!, CultureInfo.InvariantCulture)
    };

    public AccessCode? GetByType(string type) => First("Type=$v", type);

    public AccessCode? GetByCode(string code) => First("Code=$v", code);

    /// <summary>Enregistre le code ; il remplace l'ancien code du même type, qui n'est plus accepté.</summary>
    public void Save(AccessCode c) => Db.Execute(
        "INSERT OR REPLACE INTO CodeAcces(Type,Code,DateCreation) VALUES($t,$c,$d)",
        ("$t", c.Type), ("$c", c.Code), ("$d", c.CreatedAt.ToString("s")));

    // 'condition' ne reçoit que des constantes écrites ci-dessus
    private static AccessCode? First(string condition, string value)
    {
        var table = Db.Query($"SELECT Type, Code, DateCreation FROM CodeAcces WHERE {condition}", ("$v", value));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }
}
