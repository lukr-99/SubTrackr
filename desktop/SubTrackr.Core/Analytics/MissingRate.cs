namespace SubTrackr.Core.Analytics;

/// <summary>How an amount in a currency with no rate is worded (SPEC.md section 3.1).</summary>
public static class MissingRate
{
    /// <summary>Shown where a base-currency figure would be.</summary>
    public const string Figure = "No rate";

    /// <summary>The code to list for a currency; a record can carry none.</summary>
    public static string Label(string currency) =>
        string.IsNullOrWhiteSpace(currency) ? "?" : currency.ToUpperInvariant();

    /// <summary>Names the currencies left out of the totals; empty when there are none.</summary>
    public static string Note(IReadOnlyList<string> currencies)
    {
        ArgumentNullException.ThrowIfNull(currencies);
        return currencies.Count == 0
            ? ""
            : $"No exchange rate for {string.Join(", ", currencies)}. Those amounts are left out of the totals.";
    }
}
