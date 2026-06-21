using Microsoft.Extensions.Configuration;
using TenderAlert.Infrastructure.External;
using Xunit;

namespace TenderAlert.Tests;

public class LlmBudgetTests
{
    private static InMemoryLlmBudget Budget(int max)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Anthropic:MaxCallsPerDay"] = max.ToString() })
            .Build();
        return new InMemoryLlmBudget(config);
    }

    [Fact]
    public void Consume_succeeds_until_cap_then_fails()
    {
        var budget = Budget(3);

        Assert.True(budget.TryConsume());
        Assert.True(budget.TryConsume());
        Assert.True(budget.TryConsume());
        Assert.False(budget.TryConsume()); // cap reached
    }

    [Fact]
    public void Remaining_decrements_per_consume()
    {
        var budget = Budget(5);
        Assert.Equal(5, budget.Remaining);

        budget.TryConsume();
        budget.TryConsume();

        Assert.Equal(3, budget.Remaining);
    }
}
