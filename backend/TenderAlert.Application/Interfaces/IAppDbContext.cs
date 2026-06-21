using Microsoft.EntityFrameworkCore;
using TenderAlert.Domain.Entities;

namespace TenderAlert.Application.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Tender> Tenders { get; }
    DbSet<SmmeProfile> SmmeProfiles { get; }
    DbSet<TenderMatch> TenderMatches { get; }
    DbSet<AlertLog> AlertLogs { get; }
    DbSet<SyncRun> SyncRuns { get; }
    DbSet<Payment> Payments { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
