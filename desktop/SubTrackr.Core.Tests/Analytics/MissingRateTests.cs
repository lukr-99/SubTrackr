using SubTrackr.Core.Analytics;
using SubTrackr.Core.Contracts;
using SubTrackr.Core.Currency;

namespace SubTrackr.Core.Tests.Analytics;

public class MissingRateTests
{
    private static readonly DateOnly Date = new(2026, 9, 25);

    private static Subscription Monthly(string currency, long minorUnits) => new()
    {
        Id = Guid.NewGuid().ToString(),
        Cost = new Money { Currency = currency, MinorUnits = minorUnits, Exponent = 2 },
        BillingCycle = BillingCycle.Monthly,
        Status = SubStatus.Active,
    };

    [Fact]
    public void AnAmountWithoutARateStaysOutOfTheTotal()
    {
        var summary = SpendCalculator.Summarize(
            [Monthly("EUR", 1000), Monthly("XYZ", 100_000)], "EUR", OfflineFallback.For("EUR", Date), 1.50m);

        Assert.Equal(10m, summary.MonthlyBase);
    }

    [Fact]
    public void ABaseCurrencyWithoutARateIsNotTreatedAsTheEuro()
    {
        var summary = SpendCalculator.Summarize(
            [Monthly("EUR", 1000), Monthly("XYZ", 500)], "XYZ", OfflineFallback.For("XYZ", Date), 1.50m);

        Assert.Equal(5m, summary.MonthlyBase);
    }
}
