namespace Backend.Models;

// One of the 12 fixed US hubs that the app scores.
// CountyFips is the county the hub sits in (used to match FEMA NRI rows).
// Coastal marks the hurricane-exposed hubs.
public record Hub(
    string Code,
    string City,
    string State,
    double Latitude,
    double Longitude,
    string Region,
    string CountyFips,
    bool Coastal)
{
    public string DisplayName => $"{City} Hub";
}
