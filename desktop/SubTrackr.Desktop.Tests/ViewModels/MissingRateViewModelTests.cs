using SubTrackr.Core.Analytics;
using SubTrackr.Desktop.Tests.Fakes;
using SubTrackr.Desktop.Tests.Hosting;
using SubTrackr.Desktop.ViewModels;

namespace SubTrackr.Desktop.Tests.ViewModels;

/// <summary>What the screens say about a currency with no rate (SPEC.md section 3.1).</summary>
public class MissingRateViewModelTests
{
    [Fact]
    public void Totals_NameTheCurrencyLeftOut_AndKeepItsOwnSubtotal()
    {
        var totals = new SpendTotalsViewModel();

        totals.Update(Spend.Summarize(Spend.Monthly("Home", 100), Spend.Monthly("Away", 50, "XYZ")), "CZK", 0);

        Assert.Equal("100.00 Kč", totals.MonthlyText);
        Assert.Equal("No exchange rate for XYZ. Those amounts are left out of the totals.", totals.MissingRateText);
        var line = totals.CurrencyBreakdown.Single(l => l.Code == "XYZ");
        Assert.Equal("XYZ50.00 / mo", line.MonthlyOwnText);
        Assert.Equal("No rate", line.ConvertedText);
    }

    [Fact]
    public void Totals_WithEveryRate_SayNothing()
    {
        var totals = new SpendTotalsViewModel();

        totals.Update(Spend.Summarize(Spend.Monthly("Home", 100)), "CZK", 0);

        Assert.False(totals.HasMissingRate);
    }

    [Fact]
    public void Row_SaysNoRateInsteadOfAnAmountOrAVerdict()
    {
        var subscription = Spend.Monthly("Away", 50, "XYZ");
        subscription.UsesPerMonth = 10;
        var spend = Spend.Summarize(subscription).PerSub[0];

        var row = new SubscriptionRowViewModel(spend, "CZK", null);

        Assert.Equal(MissingRate.Figure, row.MonthlyBaseText);
        Assert.Equal(MissingRate.Figure, row.YearlyBaseText);
        Assert.Equal(MissingRate.Figure, row.VerdictText);
        Assert.True(row.HasVerdict);
    }

    [Fact]
    public void WhatIf_InACurrencyWithoutARate_LeavesTheTotalAlone()
    {
        using var app = TestApp.Create();
        app.Graph.Main.Open(AppPage.WhatIf);
        var whatIf = app.Graph.Main.WhatIf!;
        var before = whatIf.CurrentMonthlyText;

        whatIf.UsesPerMonth = "10";
        whatIf.Currency = "XYZ";

        Assert.Equal(before, whatIf.NewMonthlyText);
        Assert.Equal("No rate", whatIf.AddedMonthlyText);
        Assert.Equal("No rate", whatIf.CostPerUseText);
        Assert.Equal("", whatIf.VerdictText);
        Assert.Contains("XYZ", whatIf.MissingRateText, StringComparison.Ordinal);
    }
}
