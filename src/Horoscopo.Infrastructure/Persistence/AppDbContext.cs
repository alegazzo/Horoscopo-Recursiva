using Horoscopo.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Horoscopo.Infrastructure.Persistence;

public sealed class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<HoroscopeCache> HoroscopeCache => Set<HoroscopeCache>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(e => e.BirthDate).HasColumnType("date");
            entity.Property(e => e.ZodiacSign).HasMaxLength(20).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
        });

        builder.Entity<HoroscopeCache>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Sign).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Lang).HasMaxLength(5).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.Date).HasColumnType("date");
            entity.HasIndex(e => new { e.Sign, e.Date, e.Lang })
                  .IsUnique()
                  .HasDatabaseName("UQ_HoroscopeCache");
        });
    }
}
