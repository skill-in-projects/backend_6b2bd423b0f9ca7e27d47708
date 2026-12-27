using Backend.Models;
using Npgsql;

namespace Backend.Db;

// Creates the tables on start and loads the fixed hubs. Safe to run on every start.
public static class Schema
{
    private static readonly string[] Statements =
    [
        """
        CREATE TABLE IF NOT EXISTS public.hubs (
            code text PRIMARY KEY,
            city text NOT NULL,
            state text NOT NULL,
            latitude double precision NOT NULL,
            longitude double precision NOT NULL,
            region text NOT NULL,
            county_fips text NOT NULL,
            coastal boolean NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.users (
            id bigserial PRIMARY KEY,
            username text NOT NULL UNIQUE,
            password_hash text NOT NULL,
            role text NOT NULL CHECK (role IN ('analyst', 'admin')),
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.conversations (
            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
            user_id bigint NOT NULL REFERENCES public.users (id),
            title text NOT NULL DEFAULT '',
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.messages (
            id bigserial PRIMARY KEY,
            conversation_id uuid NOT NULL REFERENCES public.conversations (id) ON DELETE CASCADE,
            role text NOT NULL CHECK (role IN ('user', 'assistant')),
            content text NOT NULL,
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.risk_scores (
            id bigserial PRIMARY KEY,
            hub_code text NOT NULL REFERENCES public.hubs (code),
            family text NOT NULL CHECK (family IN ('exposure', 'current')),
            hazard text NOT NULL CHECK (hazard IN ('winter', 'hurricane', 'flood', 'heat', 'severe_storm', 'overall')),
            score numeric(5, 2) NOT NULL,
            band text NOT NULL,
            demo_data boolean NOT NULL DEFAULT false,
            computed_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.alerts (
            id bigserial PRIMARY KEY,
            hub_code text NOT NULL REFERENCES public.hubs (code),
            hazard text NOT NULL,
            previous_score numeric(5, 2) NOT NULL,
            new_score numeric(5, 2) NOT NULL,
            previous_band text NOT NULL,
            new_band text NOT NULL,
            webhook_status text,
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.traces (
            id bigserial PRIMARY KEY,
            conversation_id uuid NOT NULL REFERENCES public.conversations (id) ON DELETE CASCADE,
            step integer NOT NULL,
            kind text NOT NULL,
            payload jsonb NOT NULL,
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.api_cache (
            cache_key text PRIMARY KEY,
            payload jsonb NOT NULL,
            fetched_at timestamptz NOT NULL DEFAULT now(),
            expires_at timestamptz NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.eval_runs (
            id bigserial PRIMARY KEY,
            started_at timestamptz NOT NULL DEFAULT now(),
            finished_at timestamptz,
            passed integer NOT NULL DEFAULT 0,
            total integer NOT NULL DEFAULT 0,
            results jsonb
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.token_usage (
            id bigserial PRIMARY KEY,
            user_id bigint REFERENCES public.users (id),
            provider text NOT NULL,
            model text NOT NULL,
            input_tokens integer NOT NULL,
            output_tokens integer NOT NULL,
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS public.app_secrets (
            name text PRIMARY KEY,
            value_hash text NOT NULL,
            created_at timestamptz NOT NULL DEFAULT now()
        )
        """,
        "CREATE INDEX IF NOT EXISTS idx_risk_scores_lookup ON public.risk_scores (hub_code, family, hazard, computed_at DESC)",
        "CREATE INDEX IF NOT EXISTS idx_messages_conversation ON public.messages (conversation_id, id)",
        "CREATE INDEX IF NOT EXISTS idx_alerts_hub ON public.alerts (hub_code, hazard, created_at DESC)",
        "CREATE INDEX IF NOT EXISTS idx_traces_conversation ON public.traces (conversation_id, step)",
    ];

    private const string UpsertHub = """
        INSERT INTO public.hubs (code, city, state, latitude, longitude, region, county_fips, coastal)
        VALUES (@code, @city, @state, @latitude, @longitude, @region, @county_fips, @coastal)
        ON CONFLICT (code) DO UPDATE SET
            city = EXCLUDED.city,
            state = EXCLUDED.state,
            latitude = EXCLUDED.latitude,
            longitude = EXCLUDED.longitude,
            region = EXCLUDED.region,
            county_fips = EXCLUDED.county_fips,
            coastal = EXCLUDED.coastal
        """;

    // Runs once when the backend starts. A failure is logged and the app keeps running.
    public static async Task EnsureAsync(string connectionString, ILogger logger)
    {
        try
        {
            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            foreach (var sql in Statements)
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                await cmd.ExecuteNonQueryAsync();
            }

            foreach (var hub in HubSeedList.Hubs)
            {
                await using var cmd = new NpgsqlCommand(UpsertHub, conn);
                cmd.Parameters.AddWithValue("code", hub.Code);
                cmd.Parameters.AddWithValue("city", hub.City);
                cmd.Parameters.AddWithValue("state", hub.State);
                cmd.Parameters.AddWithValue("latitude", hub.Latitude);
                cmd.Parameters.AddWithValue("longitude", hub.Longitude);
                cmd.Parameters.AddWithValue("region", hub.Region);
                cmd.Parameters.AddWithValue("county_fips", hub.CountyFips);
                cmd.Parameters.AddWithValue("coastal", hub.Coastal);
                await cmd.ExecuteNonQueryAsync();
            }

            logger.LogInformation("Database schema and {Count} hubs are ready", HubSeedList.Hubs.Count);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database schema setup did not finish: {Message}", ex.Message);
        }
    }
}
