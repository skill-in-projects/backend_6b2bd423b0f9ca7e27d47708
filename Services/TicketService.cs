using System.Text.Json;
using Backend.Models;
using Npgsql;

namespace Backend.Services;

/// <summary>Sorts customer messages by topic and urgency with Gemini, then saves them to the tickets table.</summary>
public class TicketService
{
    private static readonly string[] Topics = { "Billing", "Technical problem", "Account", "Question", "Feedback", "Other" };
    private static readonly string[] Urgencies = { "Low", "Medium", "High" };
    private const string GeminiPath = "/v1beta/models/gemini-3.5-flash-lite:generateContent";
    private const string UnavailableMessage = "Ticket triage is unavailable right now. Try again later.";

    private readonly string _connectionString;
    private bool _tableReady;

    public TicketService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
    }

    /// <summary>Sorts all messages in one Gemini call, then saves them. Nothing is saved if Gemini does not answer.</summary>
    public async Task<List<Ticket>> TriageAndSaveAsync(IReadOnlyList<string> messages)
    {
        var labels = await ClassifyAsync(messages);

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await EnsureTableAsync(conn);

        var saved = new List<Ticket>();
        for (var i = 0; i < messages.Count; i++)
        {
            await using var cmd = new NpgsqlCommand(@"
                INSERT INTO public.tickets (message, topic, urgency)
                VALUES (@message, @topic, @urgency)
                RETURNING id, created_at", conn);
            cmd.Parameters.AddWithValue("message", messages[i]);
            cmd.Parameters.AddWithValue("topic", labels[i].Topic);
            cmd.Parameters.AddWithValue("urgency", labels[i].Urgency);
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();
            saved.Add(new Ticket(reader.GetInt64(0), messages[i], labels[i].Topic, labels[i].Urgency, reader.GetDateTime(1)));
        }
        return saved;
    }

    /// <summary>The newest saved tickets first.</summary>
    public async Task<List<Ticket>> ListAsync()
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await EnsureTableAsync(conn);

        await using var cmd = new NpgsqlCommand(@"
            SELECT id, message, topic, urgency, created_at
            FROM public.tickets
            ORDER BY id DESC
            LIMIT 200", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        var tickets = new List<Ticket>();
        while (await reader.ReadAsync())
        {
            tickets.Add(new Ticket(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetDateTime(4)));
        }
        return tickets;
    }

    private async Task EnsureTableAsync(NpgsqlConnection conn)
    {
        if (_tableReady) return;
        await using var cmd = new NpgsqlCommand(@"
            CREATE TABLE IF NOT EXISTS public.tickets (
                id bigserial PRIMARY KEY,
                message text NOT NULL,
                topic text NOT NULL,
                urgency text NOT NULL,
                created_at timestamptz NOT NULL DEFAULT now()
            )", conn);
        await cmd.ExecuteNonQueryAsync();
        _tableReady = true;
    }

    private static async Task<List<(string Topic, string Urgency)>> ClassifyAsync(IReadOnlyList<string> messages)
    {
        if (!GoogleGateway.IsConfigured) throw new TriageUnavailableException(UnavailableMessage);

        var numbered = string.Join("\n", messages.Select((m, i) => $"{i + 1}. {m}"));
        var prompt = $"Sort each customer message below. Give each one a topic ({string.Join(", ", Topics)}) " +
                     $"and an urgency ({string.Join(", ", Urgencies)}). " +
                     "Answer only with JSON in this form: {\"results\": [{\"topic\": \"...\", \"urgency\": \"...\"}]}, " +
                     "with one result per message, in the same order.\n\n" + numbered;
        var body = JsonSerializer.Serialize(new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = "application/json" },
        });

        using var response = await GoogleGateway.PostJsonAsync("gemini", GeminiPath, body);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new TriageUnavailableException(PlatformRefusal(responseText) ?? UnavailableMessage);

        List<(string Topic, string Urgency)> labels;
        try
        {
            using var doc = JsonDocument.Parse(responseText);
            var answer = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "";
            using var result = JsonDocument.Parse(answer);
            labels = result.RootElement.GetProperty("results").EnumerateArray()
                .Select(item => (
                    Topic: ValueOrDefault(item.GetProperty("topic").GetString(), Topics, "Other"),
                    Urgency: ValueOrDefault(item.GetProperty("urgency").GetString(), Urgencies, "Medium")))
                .ToList();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new TriageUnavailableException("The sorting answer could not be read. Try again.");
        }

        if (labels.Count != messages.Count) throw new TriageUnavailableException("The sorting answer did not match the tickets. Try again.");
        return labels;
    }

    private static string ValueOrDefault(string? value, string[] allowed, string fallback) =>
        allowed.Contains(value, StringComparer.OrdinalIgnoreCase) ? allowed.First(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase)) : fallback;

    /// <summary>The platform's own refusal (out of credits, a daily limit) has a "code" field; null = use the default message.</summary>
    private static string? PlatformRefusal(string responseText)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseText);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("code", out var code) || code.ValueKind != JsonValueKind.String) return null;
            return doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : UnavailableMessage;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Triage could not run right now; the message is safe to show the user.</summary>
public class TriageUnavailableException(string message) : Exception(message);
