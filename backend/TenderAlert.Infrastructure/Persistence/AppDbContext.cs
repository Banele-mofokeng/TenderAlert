using Microsoft.EntityFrameworkCore;
using TenderAlert.Application.Interfaces;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Tender> Tenders => Set<Tender>();
    public DbSet<SmmeProfile> SmmeProfiles => Set<SmmeProfile>();
    public DbSet<TenderMatch> TenderMatches => Set<TenderMatch>();
    public DbSet<AlertLog> AlertLogs => Set<AlertLog>();
    public DbSet<SyncRun> SyncRuns => Set<SyncRun>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tender>(e =>
        {
            e.HasIndex(t => t.Ocid).IsUnique();
            e.HasIndex(t => t.TenderPeriodEnd);
            e.HasIndex(t => t.Province);
            e.Property(t => t.Title).HasMaxLength(1000);
            e.Property(t => t.EstimatedValue).HasPrecision(18, 2);
        });

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(320);
            e.Property(u => u.PasswordHash).HasMaxLength(200);
        });

        modelBuilder.Entity<SmmeProfile>(e =>
        {
            e.Property(p => p.CompanyName).HasMaxLength(300);
            e.Property(p => p.WhatsAppNumber).HasMaxLength(20);
            e.Property(p => p.MinContractValue).HasPrecision(18, 2);
            e.Property(p => p.MaxContractValue).HasPrecision(18, 2);
            e.HasIndex(p => p.UserId);
            e.HasOne(p => p.User).WithMany(u => u.Profiles).HasForeignKey(p => p.UserId);
        });

        modelBuilder.Entity<TenderMatch>(e =>
        {
            e.HasIndex(m => new { m.TenderId, m.SmmeProfileId }).IsUnique();
            e.HasOne(m => m.Tender).WithMany(t => t.Matches).HasForeignKey(m => m.TenderId);
            e.HasOne(m => m.SmmeProfile).WithMany(p => p.Matches).HasForeignKey(m => m.SmmeProfileId);
        });

        modelBuilder.Entity<AlertLog>(e =>
        {
            e.HasIndex(a => new { a.SmmeProfileId, a.SentUtc });
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.HasIndex(p => p.Reference).IsUnique();
            e.HasIndex(p => p.UserId);
            e.Property(p => p.Reference).HasMaxLength(100);
            e.Property(p => p.Status).HasMaxLength(50);
        });
    }
}
