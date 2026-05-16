using FilmTicketBackend.Api.Data;
using FilmTicketBackend.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FilmTicketBackend.Api.Controllers;

[ApiController]
[Route("api/screenings")]
public class ScreeningsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ScreeningsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ScreeningResponse>>> GetAll(CancellationToken ct)
    {
        var screenings = await _db.Screenings.AsNoTracking()
            .Include(s => s.Movie)
            .Where(s => s.Movie.IsActive)
            .OrderBy(s => s.StartAtUtc)
            .Select(s => new ScreeningResponse(s.Id, s.MovieId, s.StartAtUtc, s.TotalSeats, s.Venue))
            .ToListAsync(ct);

        return Ok(screenings);
    }

    [HttpGet("by-movie/{movieId:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ScreeningResponse>>> GetByMovie(Guid movieId, CancellationToken ct)
    {
        var screenings = await _db.Screenings.AsNoTracking()
            .Include(s => s.Movie)
            .Where(s => s.MovieId == movieId && s.Movie.IsActive)
            .OrderBy(s => s.StartAtUtc)
            .Select(s => new ScreeningResponse(s.Id, s.MovieId, s.StartAtUtc, s.TotalSeats, s.Venue))
            .ToListAsync(ct);

        return Ok(screenings);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ScreeningResponse>> Create(ScreeningCreateRequest req, CancellationToken ct)
    {
        if (req.TotalSeats <= 0) return BadRequest("TotalSeats invalid");

        var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Id == req.MovieId, ct);
        if (movie is null) return BadRequest("MovieId invalid");

        var screening = new Screening
        {
            Id = Guid.NewGuid(),
            MovieId = req.MovieId,
            StartAtUtc = req.StartAtUtc,
            TotalSeats = req.TotalSeats,
            Venue = req.Venue
        };

        _db.Screenings.Add(screening);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetByMovie), new { movieId = screening.MovieId }, new ScreeningResponse(screening.Id, screening.MovieId, screening.StartAtUtc, screening.TotalSeats, screening.Venue));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ScreeningResponse>> Update(Guid id, ScreeningCreateRequest req, CancellationToken ct)
    {
        var screening = await _db.Screenings.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (screening is null) return NotFound();

        if (req.TotalSeats <= 0) return BadRequest("TotalSeats invalid");

        var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Id == req.MovieId, ct);
        if (movie is null) return BadRequest("MovieId invalid");

        screening.MovieId = req.MovieId;
        screening.StartAtUtc = req.StartAtUtc;
        screening.TotalSeats = req.TotalSeats;
        screening.Venue = req.Venue;

        await _db.SaveChangesAsync(ct);

        return Ok(new ScreeningResponse(screening.Id, screening.MovieId, screening.StartAtUtc, screening.TotalSeats, screening.Venue));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var screening = await _db.Screenings.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (screening is null) return NotFound();

        _db.Screenings.Remove(screening);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

