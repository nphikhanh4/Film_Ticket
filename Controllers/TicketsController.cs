using FilmTicketBackend.Api.Data;
using FilmTicketBackend.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FilmTicketBackend.Api.Controllers;

[ApiController]
[Route("api/tickets")]
public class TicketsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TicketsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<TicketResponse>> Create(TicketCreateRequest req, CancellationToken ct)
    {
        if (req.SeatNumbers is null || req.SeatNumbers.Count == 0) return BadRequest("SeatNumbers invalid");
        if (req.Amount <= 0) return BadRequest("Amount invalid");


        var userId = GetUserId();

        var screening = await _db.Screenings
            .Include(s => s.Movie)
            .FirstOrDefaultAsync(s => s.Id == req.ScreeningId, ct);

        if (screening is null) return NotFound("Screening not found");
        if (!screening.Movie.IsActive) return BadRequest("Movie inactive");

        // Validate seat numbers within range & distinct
        if (req.SeatNumbers.Any(s => s < 1 || s > screening.TotalSeats))
            return BadRequest($"SeatNumbers out of range. Allowed: 1..{screening.TotalSeats}");

        var distinctSeats = req.SeatNumbers.Distinct().ToList();
        if (distinctSeats.Count != req.SeatNumbers.Count)
            return BadRequest("SeatNumbers contains duplicates");

        // We currently don't store seat-level details in DB.
        // So we approximate availability by seat count of paid tickets.
        // (To fully support seat-level checks, we'd need a TicketSeat entity/table.)
        var paidSeats = await _db.Tickets
            .Where(t => t.ScreeningId == req.ScreeningId && t.Status == TicketStatus.Paid)
            .SumAsync(t => (int?)t.SeatCount, ct) ?? 0;

        var available = screening.TotalSeats - paidSeats;
        if (distinctSeats.Count > available) return BadRequest($"Not enough seats. Available={available}");

        // Enforce exact seat-level uniqueness (ScreeningId, SeatNumber)
        var alreadyTaken = await _db.TicketSeats
            .AsNoTracking()
            .Where(ts => ts.ScreeningId == req.ScreeningId && distinctSeats.Contains(ts.SeatNumber))
            .Select(ts => ts.SeatNumber)
            .Distinct()
            .ToListAsync(ct);

        if (alreadyTaken.Count > 0)
            return BadRequest($"Seat already taken: {string.Join(",", alreadyTaken.OrderBy(x => x))}");

        // Simulated payment always succeeds
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            ScreeningId = screening.Id,
            UserId = userId,
            SeatCount = distinctSeats.Count,
            Amount = distinctSeats.Count * 90000, 
            Status = TicketStatus.Paid, 
            PaymentReference = $"SIM-{Guid.NewGuid():N}"
        };

        ticket.Seats.AddRange(distinctSeats.Select(seat => new TicketSeat
        {
            TicketId = ticket.Id,
            ScreeningId = ticket.ScreeningId,
            SeatNumber = seat,
        }));

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, await ToResponseAsync(ticket, ct));


    }


    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<TicketResponse>> GetById(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();

        var ticket = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);
        if (ticket is null) return NotFound();

        return Ok(await ToResponseAsync(ticket, ct));

    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize]
    public async Task<ActionResult<CancelTicketResponse>> Cancel(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();

        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);
        if (ticket is null) return NotFound();

        if (ticket.Status == TicketStatus.Cancelled || ticket.Status == TicketStatus.Refunded)
            return BadRequest("Ticket already cancelled/refunded");

        // Allow cancel only if not too late (e.g., > 30 minutes)
        var screening = await _db.Screenings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == ticket.ScreeningId, ct);
        if (screening is null) return BadRequest("Screening missing");
        if (screening.StartAtUtc <= DateTime.UtcNow.AddMinutes(-30))
            return BadRequest("Cannot cancel within 30 minutes of start time");

        ticket.Status = TicketStatus.Refunded;
        ticket.CancelledAtUtc = DateTime.UtcNow;
        ticket.RefundedAtUtc = DateTime.UtcNow;

        // Seat becomes free immediately
        var seats = await _db.TicketSeats.Where(ts => ts.TicketId == ticket.Id).ToListAsync(ct);
        _db.TicketSeats.RemoveRange(seats);

        await _db.SaveChangesAsync(ct);

        return Ok(new CancelTicketResponse(ticket.Id, ticket.Status));

    }

    private Guid GetUserId()
    {
        var sub = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(sub, out var userId)) throw new UnauthorizedAccessException();
        return userId;
    }

    private async Task<TicketResponse> ToResponseAsync(Ticket t, CancellationToken ct)
    {
        var seatNumbers = await _db.TicketSeats
            .AsNoTracking()
            .Where(ts => ts.TicketId == t.Id)
            .OrderBy(ts => ts.SeatNumber)
            .Select(ts => ts.SeatNumber)
            .ToListAsync(ct);

        return new TicketResponse(
            t.Id,
            t.ScreeningId,
            t.SeatCount,
            seatNumbers,
            t.Amount,
            t.Status,
            t.PaymentReference,
            t.CreatedAtUtc
        );
    }


}

