namespace FilmTicketBackend.Api.Domain;

public record RegisterRequest(string Username, string Password);
public record LoginRequest(string Username, string Password);

public record AuthResponse(string AccessToken, DateTime ExpiresAtUtc);

public record MovieCreateRequest(string Title, string? Description, int DurationMinutes, string? Director, string? Genres, string? CoverImageUrl);
public record MovieUpdateRequest(string Title, string? Description, int DurationMinutes, bool IsActive, string? Director, string? Genres, string? CoverImageUrl);
public record MovieResponse(Guid Id, string Title, string? Description, int DurationMinutes, bool IsActive, string? Director, string? Genres, string? CoverImageUrl);


public record ScreeningCreateRequest(Guid MovieId, DateTime StartAtUtc, int TotalSeats, string? Venue);
public record ScreeningResponse(Guid Id, Guid MovieId, DateTime StartAtUtc, int TotalSeats, string? Venue);

public record TicketCreateRequest(Guid ScreeningId, List<int> SeatNumbers, decimal Amount);
public record TicketResponse(Guid Id, Guid ScreeningId, int SeatCount, List<int> SeatNumbers, decimal Amount, TicketStatus Status, string? PaymentReference, DateTime CreatedAtUtc);


public record CancelTicketResponse(Guid TicketId, TicketStatus Status);


