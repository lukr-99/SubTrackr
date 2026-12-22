using System.Globalization;
using System.Text.Json;
using SubTrackr.Core.Analytics;
using SubTrackr.Core.Contracts;
using SubTrackr.Core.Currency;

namespace SubTrackr.Core.Tests;

public class MissingRateVectorTests
{
    private static readonly JsonElement Root = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "vectors", "missing-rate.json"))).RootElement;

    public static IEnumerable<object[]> CaseIds() =>
        Root.GetProperty("cases").EnumerateArray().Select(c => new object[] { c.GetProperty("id").GetString()! });

    [Theory]
    [MemberData(nameof(CaseIds))]
    public void Matches_vector(string id)
    {
        var testCase = Root.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);
        var precision = Root.GetProperty("comparePrecision").GetInt32();
        var expected = testCase.GetProperty("expected");

        var summary = SpendCalculator.Summarize(
            testCase.GetProperty("subscriptions").EnumerateArray().Select(Subscription).ToList(),
            testCase.GetProperty("base").GetString()!,
            Table(testCase),
            Decimal(testCase.GetProperty("worthThreshold"))!.Value);

        Assert.Equal(Decimal(expected.GetProperty("monthlyBase")), Round(summary.MonthlyBase, precision));
        Assert.Equal(Decimal(expected.GetProperty("yearlyBase")), Round(summary.YearlyBase, precision));
        Assert.Equal(
            expected.GetProperty("missingCurrencies").EnumerateArray().Select(c => c.GetString()!),
            summary.MissingCurrencies);

        Assert.Equal(
            expected.GetProperty("perCurrency").EnumerateArray().Select(c => (
                c.GetProperty("currency").GetString()!,
                Decimal(c.GetProperty("monthly"))!.Value,
                Decimal(c.GetProperty("monthlyBase")))),
            summary.PerCurrency
                .OrderBy(c => c.Currency, StringComparer.Ordinal)
                .Select(c => (c.Currency, Round(c.Monthly, precision)!.Value, Round(c.MonthlyBase, precision))));

        Assert.Equal(
            expected.GetProperty("byCategory").EnumerateObject()
                .Select(c => (c.Name, Decimal(c.Value)!.Value))
                .OrderBy(c => c.Name, StringComparer.Ordinal),
            summary.ByCategory
                .Select(c => (c.Category, Round(c.MonthlyBase, precision)!.Value))
                .OrderBy(c => c.Category, StringComparer.Ordinal));

        Assert.Equal(
            expected.GetProperty("perSubscription").EnumerateArray().Select(s => (
                s.GetProperty("id").GetString()!,
                Decimal(s.GetProperty("monthlyBase")),
                Decimal(s.GetProperty("costPerUse")),
                s.GetProperty("verdict").GetString()!)),
            summary.PerSub.Select(p => (
                p.Subscription.Id,
                Round(p.MonthlyBase, precision),
                Round(p.CostPerUse, precision),
                Name(p.Verdict))));
    }

    private static ExchangeRateTable Table(JsonElement testCase)
    {
        var anchor = testCase.GetProperty("base").GetString()!;
        var date = new DateOnly(2026, 9, 25);
        if (testCase.GetProperty("table").GetString() == "offline")
        {
            return OfflineFallback.For(anchor, date);
        }

        var rates = testCase.GetProperty("ratesPerAnchor").EnumerateObject()
            .ToDictionary(r => r.Name, r => Decimal(r.Value)!.Value);
        return new ExchangeRateTable(anchor, rates, date);
    }

    private static Subscription Subscription(JsonElement source) => new()
    {
        Id = source.GetProperty("id").GetString()!,
        Cost = new Money
        {
            Currency = source.GetProperty("currency").GetString()!,
            MinorUnits = (long)(Decimal(source.GetProperty("amount"))!.Value * 100m),
            Exponent = 2,
        },
        BillingCycle = BillingCycle.Monthly,
        Category = source.GetProperty("category").GetString()!,
        UsesPerMonth = source.GetProperty("usesPerMonth").GetDouble(),
        Status = Optional(source, "status") == "PAUSED" ? SubStatus.Paused : SubStatus.Active,
        WorthMode = Optional(source, "worthMode") switch
        {
            "ESSENTIAL" => WorthMode.Essential,
            "WORTH" => WorthMode.Worth,
            "NOT_WORTH" => WorthMode.NotWorth,
            _ => WorthMode.Auto,
        },
    };

    private static string? Optional(JsonElement source, string name) =>
        source.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static decimal? Decimal(JsonElement value) =>
        value.ValueKind == JsonValueKind.Null ? null : decimal.Parse(value.GetString()!, CultureInfo.InvariantCulture);

    private static decimal? Round(decimal? value, int precision) =>
        value is { } v ? decimal.Round(v, precision, MidpointRounding.AwayFromZero) : null;

    private static string Name(WorthVerdict verdict) => verdict switch
    {
        WorthVerdict.Worth => "WORTH",
        WorthVerdict.NotWorth => "NOT_WORTH",
        WorthVerdict.Essential => "ESSENTIAL",
        _ => "UNKNOWN",
    };
}
