using System.Text;
using FilmTicketBackend.Api.Data;
using FilmTicketBackend.Api.Domain;
using FilmTicketBackend.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "FilmTicketBackend.Api", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "JWT Authorization header. Example: 'Authorization: Bearer {token}'"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("DefaultConnection")
             ?? throw new InvalidOperationException("DefaultConnection missing");

    options.UseSqlServer(cs);
});

builder.Services.AddScoped<PasswordHasher>();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddSingleton<JwtService>();
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtOptions>>().Value);


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? throw new InvalidOperationException("Jwt config missing");
        var keyBytes = Encoding.UTF8.GetBytes(jwt.Key);

        var signingKey = new SymmetricSecurityKey(keyBytes);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = signingKey,
            // Allow tokens with no kid header by accepting the single configured key.
            RequireSignedTokens = false,
            ClockSkew = TimeSpan.FromSeconds(30),
            // Important for [Authorize(Roles="Admin")] using ClaimTypes.Role
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = ctx =>
            {
                var logger = ctx.HttpContext.RequestServices
                    .GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
                    .CreateLogger("JwtAuth");

                logger.LogError(ctx.Exception, "JWT authentication failed. Message={Message}", ctx.Exception.Message);
                return Task.CompletedTask;
            },
            OnChallenge = ctx =>
            {
                var logger = ctx.HttpContext.RequestServices
                    .GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
                    .CreateLogger("JwtAuth");

                logger.LogWarning("JWT challenge triggered. Error={Error}, Description={ErrorDescription}", ctx.Error, ctx.ErrorDescription);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});

var corsSection = builder.Configuration.GetSection("Cors:AllowedOrigins");
var allowedOrigins = corsSection.Get<List<string>>() ?? new List<string>();
builder.Services.AddCors(o =>
{
    o.AddPolicy("DefaultCors", policy =>
    {
        if (allowedOrigins.Count == 0)
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        else
            policy.WithOrigins(allowedOrigins.ToArray())
                .AllowAnyHeader()
                .AllowAnyMethod();
    });
});


builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Seed (safe - won't crash if SQL Server isn't reachable yet)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher>();

    try
    {
        // Ensure schema
        await db.Database.MigrateAsync();

        if (!await db.Roles.AnyAsync(r => r.Name == "Admin"))
        {
            db.Roles.Add(new Role { Id = Guid.NewGuid(), Name = "Admin" });
            await db.SaveChangesAsync();
        }

        // Seed admin from config (no hard-coded credentials)
        var adminUsername = builder.Configuration["Admin:Username"] ?? "admin";
        var adminPassword = builder.Configuration["Admin:Password"] ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(adminPassword) && !await db.Users.AnyAsync(u => u.Username == adminUsername))
        {
            hasher.CreatePasswordHash(adminPassword, out var salt, out var hash);

            var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = adminUsername,
                PasswordHash = hash,
                PasswordSalt = salt,
            };

            user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id, User = user, Role = adminRole });
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }
    }
    catch
    {
        // Skip seeding when SQL Server is not reachable yet.
    }
}


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("DefaultCors");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

