using SubTrackr.Core.Contracts;

namespace SubTrackr.Core.Analytics;

/// <summary>
/// Per-subscription computed figures, all in base currency unless noted. The base-currency figures
/// are null when the currency has no rate (SPEC.md section 3.1).
/// </summary>
public sealed record SubscriptionSpend(
    Subscription Subscription,
    decimal MonthlyOwn,      // in the sub's own currency
    decimal? MonthlyBase,
    decimal? YearlyBase,
    decimal? CostPerUse,
    WorthVerdict Verdict);
