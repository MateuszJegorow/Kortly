using Kortly.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Kortly.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<AppUser>().Property(u => u.FullName).HasMaxLength(80);

        var service = builder.Entity<Service>();
        service.Property(s => s.Name).HasMaxLength(80);
        service.Property(s => s.Description).HasMaxLength(300);
        service.Property(s => s.Price).HasConversion<int>();
        service.Property(s => s.Image).HasMaxLength(20);

        var slot = builder.Entity<TimeSlot>();
        slot.HasOne(t => t.Service).WithMany(s => s.TimeSlots).OnDelete(DeleteBehavior.Restrict);
        slot.HasIndex(t => new { t.ServiceId, t.Start }).IsUnique().HasFilter("IsActive = 1");
        slot.Property(t => t.Start).IsConcurrencyToken();
        slot.Property(t => t.IsActive).IsConcurrencyToken();

        var reservation = builder.Entity<Reservation>();
        reservation.HasOne(r => r.User).WithMany(u => u.Reservations).OnDelete(DeleteBehavior.Restrict);
        reservation.HasOne(r => r.TimeSlot).WithMany(t => t.Reservations).OnDelete(DeleteBehavior.Restrict);
        reservation.Property(r => r.FullName).HasMaxLength(80);
        reservation.Property(r => r.Phone).HasMaxLength(30);
        reservation.Property(r => r.Notes).HasMaxLength(300);
        reservation.Property(r => r.Status).IsConcurrencyToken();
        reservation.Property(r => r.TimeSlotId).IsConcurrencyToken();

        // Anulowanie lub odrzucenie zwalnia godzinę, ale zostawia wpis w historii.
        reservation.HasIndex(r => r.TimeSlotId).IsUnique()
            .HasFilter($"Status IN ({(int)ReservationStatus.Pending}, {(int)ReservationStatus.Approved})");
    }
}
