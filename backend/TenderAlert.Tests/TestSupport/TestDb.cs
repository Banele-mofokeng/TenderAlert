using Microsoft.EntityFrameworkCore;
using TenderAlert.Infrastructure.Persistence;

namespace TenderAlert.Tests.TestSupport;

/// <summary>Spins up an isolated EF Core in-memory AppDbContext per test.</summary>
public static class TestDb
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"ta-tests-{Guid.NewGuid()}")
            .EnableSensitiveDataLogging()
            .Options;
        return new AppDbContext(options);
    }
}
