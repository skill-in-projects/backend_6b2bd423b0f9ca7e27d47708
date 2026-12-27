namespace Backend.Config;

// Settings for the weather risk app, read from the "WeatherRisk" section of appsettings.json.
public class WeatherRiskOptions
{
    // "dev" or "prod". In prod, the app refuses to start with default passwords or secrets.
    public string AppEnv { get; set; } = "dev";

    // "demo" = sample forecast and alerts are used. The bundled history and FEMA files are real snapshots.
    public string DataMode { get; set; } = "demo";

    // A change of at least this many points in CURRENT RISK fires an alert.
    public int AlertPointThreshold { get; set; } = 5;
}
