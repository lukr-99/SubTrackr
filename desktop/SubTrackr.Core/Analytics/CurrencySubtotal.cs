namespace SubTrackr.Core.Analytics;

/// <summary>
/// Active spend in one currency before conversion, with the month's worth in the base currency, or
/// null when there is no rate.
/// </summary>
public sealed record CurrencySubtotal(string Currency, decimal Monthly, decimal Yearly, decimal? MonthlyBase);
