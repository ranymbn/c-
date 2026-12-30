using BibliothequeITBS.Models;
using System.Data;

namespace BibliothequeITBS.Data;

public sealed class SpaceRepository
{
    private const string PlaceSelect = """
        SELECT p.Id, p.Numero, p.ZoneId, p.Active, z.Nom AS ZoneNom, z.Type AS ZoneType
        FROM Place p JOIN Zone z ON z.Id=p.ZoneId
        """;

    private static Place MapPlace(DataRow r) => new()
    {
        Id = Convert.ToInt64(r["Id"]),
        Number = r["Numero"].ToString()!,
        ZoneId = Convert.ToInt64(r["ZoneId"]),
        IsActive = Convert.ToInt32(r["Active"]) == 1,
        ZoneName = r["ZoneNom"].ToString()!,
        ZoneType = r["ZoneType"].ToString()!
    };

    public List<Place> GetPlaces() =>
        Db.Query($"{PlaceSelect} ORDER BY z.Nom, p.Numero").Rows.Cast<DataRow>().Select(MapPlace).ToList();

    public List<Place> GetActivePlaces() =>
        Db.Query($"{PlaceSelect} WHERE p.Active=1 ORDER BY z.Nom, p.Numero").Rows.Cast<DataRow>().Select(MapPlace).ToList();

    public Place? GetPlace(long id)
    {
        var table = Db.Query($"{PlaceSelect} WHERE p.Id=$id", ("$id", id));
        return table.Rows.Count == 0 ? null : MapPlace(table.Rows[0]);
    }

    public List<Zone> GetZones() =>
        Db.Query("SELECT Id, Nom, Type FROM Zone ORDER BY Nom").Rows.Cast<DataRow>()
          .Select(r => new Zone { Id = Convert.ToInt64(r["Id"]), Name = r["Nom"].ToString()!, Type = r["Type"].ToString()! }).ToList();

    public void AddZone(Zone z) =>
        Db.Execute("INSERT INTO Zone(Nom,Type) VALUES($n,$t)", ("$n", z.Name), ("$t", z.Type));

    public void AddPlace(Place p) =>
        Db.Execute("INSERT INTO Place(Numero,ZoneId) VALUES($n,$z)", ("$n", p.Number), ("$z", p.ZoneId));

    public bool SetPlaceActive(long id, bool active) =>
        Db.Execute("UPDATE Place SET Active=$a WHERE Id=$id", ("$a", active ? 1 : 0), ("$id", id)) > 0;
}
