using SubTrackr.Core.Contracts;
using SubTrackr.Core.Currency;

namespace SubTrackr.Core.Analytics;

/// <summary>
/// Rolls a set of subscriptions into totals. Active-spend totals exclude PAUSED and
/// soft-deleted records (SPEC.md §4), and amounts without a rate (§3.1). Uses <see cref="Normalization"/> + the rate table.
/// </summary>
public static class SpendCalculator
{
    public static SpendSummary Summarize(
        IEnumerable<Subscription> subscriptions,
        string baseCurrency,
        ExchangeRateTable rates,
        decimal worthThreshold)
    {
        baseCurrency = baseCurrency.ToUpperInvariant();
        var perSub = new List<SubscriptionSpend>();

        foreach (var s in subscriptions)
        {
            if (!string.IsNullOrEmpty(s.DeletedAt)) continue;

            var costOwn = s.Cost.ToDecimal();
            var monthlyOwn = Normalization.MonthlyEquivalent(costOwn, s.BillingCycle, s.CustomDays);
            var monthlyBase = rates.TryConvert(monthlyOwn, s.Cost.Currency, baseCurrency);
            var yearlyBase = monthlyBase * 12m;
            decimal? cpu = monthlyBase is { } amount ? WorthIt.CostPerUse(amount, s.UsesPerMonth) : null;
            // Without an amount there is nothing to judge, so only the manual modes still give a verdict.
            var verdict = WorthIt.Evaluate(monthlyBase ?? 0m, monthlyBase is null ? 0 : s.UsesPerMonth, worthThreshold, s.WorthMode);

            perSub.Add(new SubscriptionSpend(s, monthlyOwn, monthlyBase, yearlyBase, cpu, verdict));
        }

        var active = perSub.Where(p => p.Subscription.Status != SubStatus.Paused).ToList();

        var converted = active.Where(p => p.MonthlyBase is not null).ToList();
        var monthlyTotal = converted.Sum(p => p.MonthlyBase!.Value);

        var perCurrency = active
            .GroupBy(p => p.Subscription.Cost.Currency.ToUpperInvariant())
            .Select(g => new CurrencySubtotal(
                g.Key,
                g.Sum(p => p.MonthlyOwn),
                g.Sum(p => p.MonthlyOwn) * 12m,
                rates.TryConvert(g.Sum(p => p.MonthlyOwn), g.Key, baseCurrency)))
            .OrderByDescending(c => c.Monthly)
            .ToList();

        var byCategory = converted
            .GroupBy(p => string.IsNullOrWhiteSpace(p.Subscription.Category) ? "Uncategorized" : p.Subscription.Category)
            .Select(g => new CategorySlice(g.Key, g.Sum(p => p.MonthlyBase!.Value), g.Sum(p => p.MonthlyBase!.Value) * 12m))
            .OrderByDescending(c => c.MonthlyBase)
            .ToList();

        var missing = active
            .Where(p => p.MonthlyBase is null)
            .Select(p => MissingRate.Label(p.Subscription.Cost.Currency))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        return new SpendSummary(
            baseCurrency,
            monthlyTotal,
            monthlyTotal * 12m,
            perSub,
            perCurrency,
            byCategory,
            missing);
    }
}
