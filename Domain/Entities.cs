namespace FilmTicketBackend.Api.Domain;

public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string PasswordSalt { get; set; } = default!;

    public List<UserRole> UserRoles { get; set; } = new();
    public List<Ticket> Tickets { get; set; } = new();
}

public class Role
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;

    public List<UserRole> UserRoles { get; set; } = new();
}

public class UserRole
{
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;

    public Guid RoleId { get; set; }
    public Role Role { get; set; } = default!;
}

public class Movie
{
    public Guid Id { get; set; }
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsActive { get; set; } = true;

    public string? Director { get; set; }
    public string? Genres { get; set; }
    public string? CoverImageUrl { get; set; }

    public List<Screening> Screenings { get; set; } = new();
}


public class Screening
{
    public Guid Id { get; set; }
    public Guid MovieId { get; set; }
    public Movie Movie { get; set; } = default!;

    public DateTime StartAtUtc { get; set; }
    public int TotalSeats { get; set; }
    public string? Venue { get; set; }

    public List<Ticket> Tickets { get; set; } = new();
}

public enum TicketStatus
{
    Pending = 0,
    Paid = 1,
    Cancelled = 2,
    Refunded = 3
}

public class Ticket
{
    public Guid Id { get; set; }
    public Guid ScreeningId { get; set; }
    public Screening Screening { get; set; } = default!;

    public Guid UserId { get; set; }
    public User User { get; set; } = default!;

    public int SeatCount { get; set; }
    public decimal Amount { get; set; }

    public TicketStatus Status { get; set; } = TicketStatus.Pending;

    public string? PaymentReference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAtUtc { get; set; }
    public DateTime? RefundedAtUtc { get; set; }

    public List<TicketSeat> Seats { get; set; } = new();
}

public class TicketSeat
{
    public Guid TicketId { get; set; }
    public Ticket Ticket { get; set; } = default!;

    public Guid ScreeningId { get; set; }
    public int SeatNumber { get; set; }
}


