using FilmTicketBackend.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FilmTicketBackend.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Screening> Screenings => Set<Screening>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketSeat> TicketSeats => Set<TicketSeat>();





    protected override void OnModelCreating(ModelBuilder modelBuilder)

    {
        base.OnModelCreating(modelBuilder);


        modelBuilder.Entity<User>(b =>
        {
            b.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<UserRole>(b =>
        {
            b.HasKey(x => new { x.UserId, x.RoleId });
        });

        modelBuilder.Entity<Role>(b =>
        {
            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Movie>(b =>
        {
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Screening>(b =>
        {
            b.Property(x => x.Venue).HasMaxLength(200);
        });

        modelBuilder.Entity<Ticket>(b =>
        {
            b.Property(x => x.PaymentReference).HasMaxLength(100);
        });

        // Relationships
        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId);

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId);

        modelBuilder.Entity<Screening>()
            .HasOne(s => s.Movie)
            .WithMany(m => m.Screenings)
            .HasForeignKey(s => s.MovieId);

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.Screening)
            .WithMany(s => s.Tickets)
            .HasForeignKey(t => t.ScreeningId);

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.User)
            .WithMany(u => u.Tickets)
            .HasForeignKey(t => t.UserId);

        modelBuilder.Entity<TicketSeat>(b =>
        {
            b.HasKey(x => new { x.TicketId, x.SeatNumber });
            b.HasIndex(x => new { x.ScreeningId, x.SeatNumber }).IsUnique();

            b.Property(x => x.SeatNumber).IsRequired();

            b.HasOne(x => x.Ticket)
                .WithMany(t => t.Seats)
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}


