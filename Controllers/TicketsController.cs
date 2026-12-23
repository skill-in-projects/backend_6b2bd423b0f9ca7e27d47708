using Backend.Models;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>Ticket triage: sort customer messages by topic and urgency, and list the saved tickets.</summary>
[ApiController]
[Route("api/tickets")]
public class TicketsController : ControllerBase
{
    private const int MaxMessages = 20;
    private const int MaxLength = 2000;
    private readonly TicketService _tickets;

    public TicketsController(TicketService tickets) => _tickets = tickets;

    /// <summary>GET /api/tickets - The saved tickets, newest first.</summary>
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await _tickets.ListAsync());

    /// <summary>POST /api/tickets/triage - Sort the messages (one per line) and save them.</summary>
    [HttpPost("triage")]
    public async Task<IActionResult> Triage([FromBody] TriageRequest request)
    {
        var messages = (request.Messages ?? new List<string>()).Select(m => m.Trim()).Where(m => m.Length > 0).ToList();
        if (messages.Count == 0) return BadRequest(new { error = "Write at least one ticket." });
        if (messages.Count > MaxMessages) return BadRequest(new { error = $"Triage up to {MaxMessages} tickets at a time." });
        if (messages.Any(m => m.Length > MaxLength)) return BadRequest(new { error = $"Each ticket can be up to {MaxLength} characters." });

        try
        {
            var saved = await _tickets.TriageAndSaveAsync(messages);
            return Ok(new { status = "ok", tickets = saved });
        }
        catch (TriageUnavailableException ex)
        {
            return Ok(new { status = "unavailable", message = ex.Message });
        }
    }
}
