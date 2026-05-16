using FilmTicketBackend.Api.Data;
using FilmTicketBackend.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FilmTicketBackend.Api.Controllers;

[ApiController]
[Route("api/movies")]
public class MoviesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MoviesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<MovieResponse>>> GetAll(CancellationToken ct)
    {
        var movies = await _db.Movies.AsNoTracking()
            .Where(m => m.IsActive)
            .Select(m => new MovieResponse(m.Id, m.Title, m.Description, m.DurationMinutes, m.IsActive, m.Director, m.Genres, m.CoverImageUrl))
            .ToListAsync(ct);


        return Ok(movies);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<MovieResponse>> GetById(Guid id, CancellationToken ct)
    {
        var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);
        if (movie is null) return NotFound();
        return Ok(new MovieResponse(movie.Id, movie.Title, movie.Description, movie.DurationMinutes, movie.IsActive, movie.Director, movie.Genres, movie.CoverImageUrl));

    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MovieResponse>> Create(MovieCreateRequest req, CancellationToken ct)
    {
        if (req.DurationMinutes <= 0) return BadRequest("DurationMinutes invalid");

        var movie = new Movie
        {
            Id = Guid.NewGuid(),
            Title = req.Title,
            Description = req.Description,
            DurationMinutes = req.DurationMinutes,
            Director = req.Director,
            Genres = req.Genres,
            CoverImageUrl = req.CoverImageUrl,
            IsActive = true
        };

        _db.Movies.Add(movie);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = movie.Id }, new MovieResponse(movie.Id, movie.Title, movie.Description, movie.DurationMinutes, movie.IsActive, movie.Director, movie.Genres, movie.CoverImageUrl));

    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MovieResponse>> Update(Guid id, MovieUpdateRequest req, CancellationToken ct)
    {
        var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (movie is null) return NotFound();

        movie.Title = req.Title;
        movie.Description = req.Description;
        movie.DurationMinutes = req.DurationMinutes;
        movie.Director = req.Director;
        movie.Genres = req.Genres;
        movie.CoverImageUrl = req.CoverImageUrl;
        movie.IsActive = req.IsActive;


        await _db.SaveChangesAsync(ct);
        return Ok(new MovieResponse(movie.Id, movie.Title, movie.Description, movie.DurationMinutes, movie.IsActive, movie.Director, movie.Genres, movie.CoverImageUrl));

    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var movie = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (movie is null) return NotFound();

        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

