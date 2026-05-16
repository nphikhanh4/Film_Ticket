using FilmTicketBackend.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FilmTicketBackend.Api.Data;

public static class SeedData
{
    public static async Task EnsureSeedAsync(AppDbContext db, CancellationToken ct)
    {
        // Roles
        if (!await db.Roles.AnyAsync(ct))
        {
            var adminRole = new Role { Id = Guid.NewGuid(), Name = "Admin" };
            db.Roles.Add(adminRole);
            await db.SaveChangesAsync(ct);
        }

        var admin = await db.Roles.FirstAsync(r => r.Name == "Admin", ct);

        // Users: seed admin username/password
        if (!await db.Users.AnyAsync(ct))
        {
            // Password will be set by caller (PasswordHasher) after resolve.
        }

        // We store placeholder - will be ensured in Program.cs where PasswordHasher exists.
    }

    public static async Task EnsureAdminUserAsync(AppDbContext db, string username, string passwordHash, string passwordSalt, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.Username == username, ct)) return;

        var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin", ct);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
        };

        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id, User = user, Role = adminRole });

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
    }
}

