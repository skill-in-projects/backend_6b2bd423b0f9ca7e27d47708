namespace Backend.Models;

/// <summary>A customer message after triage: its topic and urgency, as saved.</summary>
public record Ticket(long Id, string Message, string Topic, string Urgency, DateTime CreatedAt);

/// <summary>The messages to sort, one per item.</summary>
public record TriageRequest(List<string>? Messages);
