using FilmTicketBackend.Api.Data;
using FilmTicketBackend.Api.Domain;
using FilmTicketBackend.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FilmTicketBackend.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly JwtService _jwt;

    public AuthController(AppDbContext db, PasswordHasher hasher, JwtService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            return BadRequest("Username/password invalid");

        if (await _db.Users.AnyAsync(u => u.Username == req.Username, ct))
            return Conflict("Username already exists");

        _hasher.CreatePasswordHash(req.Password, out var salt, out var hash);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = req.Username,
            PasswordHash = hash,
            PasswordSalt = salt
        };

        _db.Users.Add(user);

        // default role? none
        await _db.SaveChangesAsync(ct);

        var token = await CreateTokenForUser(user.Id, ct);
        return Ok(token);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req, CancellationToken ct)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == req.Username, ct);

        if (user is null) return Unauthorized();

        var ok = _hasher.Verify(req.Password, user.PasswordSalt, user.PasswordHash);
        if (!ok) return Unauthorized();

        var token = _jwt.CreateAccessToken(user.Id, user.Username, user.UserRoles.Select(ur => ur.Role.Name));
        return Ok(new AuthResponse(token.token, token.expiresAtUtc));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<object>> Me(CancellationToken ct)
    {
        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                         ?? User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;

        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var user = await _db.Users.FirstAsync(u => u.Id == userId, ct);
        return Ok(new { user.Id, user.Username });
    }

    private async Task<AuthResponse> CreateTokenForUser(Guid userId, CancellationToken ct)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstAsync(u => u.Id == userId, ct);

        var token = _jwt.CreateAccessToken(user.Id, user.Username, user.UserRoles.Select(ur => ur.Role.Name));
        return new AuthResponse(token.token, token.expiresAtUtc);
    }
}

