namespace Backend.Models;

// The 12 fixed hubs, inserted or updated in the database on every start.
public static class HubSeedList
{
    public static readonly IReadOnlyList<Hub> Hubs =
    [
        new("seattle", "Seattle", "WA", 47.6062, -122.3321, "West", "53033", false),
        new("denver", "Denver", "CO", 39.7392, -104.9903, "Mountain", "08031", false),
        new("dallas", "Dallas", "TX", 32.7767, -96.7970, "South", "48113", false),
        new("houston", "Houston", "TX", 29.7604, -95.3698, "South", "48201", true),
        new("miami", "Miami", "FL", 25.7617, -80.1918, "Southeast", "12086", true),
        new("atlanta", "Atlanta", "GA", 33.7490, -84.3880, "Southeast", "13121", false),
        new("chicago", "Chicago", "IL", 41.8781, -87.6298, "Midwest", "17031", false),
        new("minneapolis", "Minneapolis", "MN", 44.9778, -93.2650, "Midwest", "27053", false),
        new("detroit", "Detroit", "MI", 42.3314, -83.0458, "Midwest", "26163", false),
        new("kansas-city", "Kansas City", "MO", 39.0997, -94.5786, "Midwest", "29095", false),
        new("new-york", "New York", "NY", 40.7128, -74.0060, "Northeast", "36061", true),
        new("phoenix", "Phoenix", "AZ", 33.4484, -112.0740, "West", "04013", false),
    ];
}
