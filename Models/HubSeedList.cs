namespace Backend.Models;

// The fixed hubs, inserted into the database on first start.
// Only the four Midwest hubs are listed so far. The other eight still need to be added.
public static class HubSeedList
{
    public static readonly IReadOnlyList<Hub> Hubs =
    [
        new("chicago", "Chicago", "IL"),
        new("minneapolis", "Minneapolis", "MN"),
        new("detroit", "Detroit", "MI"),
        new("kansas-city", "Kansas City", "MO"),
    ];
}
