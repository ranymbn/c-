using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class SpaceController
{
    private readonly SpaceRepository spaces = new();

    public List<Place> GetPlaces() => spaces.GetPlaces();
    public List<Zone> GetZones() => spaces.GetZones();

    public void AddZone(Zone zone)
    {
        zone.Normalize();
        zone.Validate();
        spaces.AddZone(zone);
    }

    public void AddPlace(Place place)
    {
        place.Normalize();
        place.Validate();
        spaces.AddPlace(place);
    }

    public void TogglePlace(long id)
    {
        var place = spaces.GetPlace(id) ?? throw new InvalidOperationException("Cette place n'existe plus.");
        place.Toggle();
        spaces.SetPlaceActive(place.Id, place.IsActive);
    }
}
