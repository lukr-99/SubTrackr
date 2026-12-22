using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using SubTrackr.Core;
using SubTrackr.Core.Analytics;
using SubTrackr.Core.Contracts;
using SubTrackr.Core.Currency;
using SubTrackr.Core.Subscriptions;
using SubTrackr.Desktop.Services;

namespace SubTrackr.Desktop.ViewModels;

/// <summary>Non-persisted scenario: "if I added this, what happens to my totals — and is it worth it?"</summary>
public sealed partial class WhatIfViewModel : ObservableObject
{
    private readonly SubscriptionLedger _ledger;
    private readonly ExchangeRates _rates;
    private readonly decimal _currentMonthly;
    private readonly IReadOnlyList<string> _currentMissing;

    public WhatIfViewModel(SubscriptionLedger ledger, ExchangeRates rates)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(rates);
        _ledger = ledger;
        _rates = rates;
        _selectedCycle = Cycles[1];
        var current = SpendCalculator.Summarize(ledger.LiveSubscriptions, ledger.BaseCurrency, rates.Table, ledger.WorthThreshold);
        _currentMonthly = current.MonthlyBase;
        _currentMissing = current.MissingCurrencies;
        Recompute();
    }

    public IReadOnlyList<string> Currencies => Formatting.CommonCurrencies;
    public IReadOnlyList<CycleOption> Cycles { get; } = new[]
    {
        new CycleOption(BillingCycle.Weekly, "Weekly"),
        new CycleOption(BillingCycle.Monthly, "Monthly"),
        new CycleOption(BillingCycle.Quarterly, "Quarterly"),
        new CycleOption(BillingCycle.Semiannual, "Every 6 months"),
        new CycleOption(BillingCycle.Annual, "Annual"),
        new CycleOption(BillingCycle.CustomDays, "Custom (days)"),
    };

    [ObservableProperty] private string _name = "New subscription";
    [ObservableProperty] private string _amount = "9.99";
    [ObservableProperty] private string _currency = "EUR";
    [ObservableProperty] private CycleOption _selectedCycle;
    [ObservableProperty] private string _customDays = "30";
    [ObservableProperty] private string _usesPerMonth = "0";

    public bool ShowCustomDays => SelectedCycle?.Cycle == BillingCycle.CustomDays;

    // outputs
    [ObservableProperty] private string _currentMonthlyText = "";
    [ObservableProperty] private string _currentYearlyText = "";
    [ObservableProperty] private string _missingRateText = "";
    [ObservableProperty] private string _addedMonthlyText = "";
    [ObservableProperty] private string _newMonthlyText = "";
    [ObservableProperty] private string _newYearlyText = "";
    [ObservableProperty] private string _deltaText = "";
    [ObservableProperty] private string _costPerUseText = "";
    [ObservableProperty] private string _verdictText = "";
    [ObservableProperty] private WorthVerdict _verdict = WorthVerdict.Unknown;

    partial void OnAmountChanged(string value) => Recompute();
    partial void OnCurrencyChanged(string value) => Recompute();
    partial void OnUsesPerMonthChanged(string value) => Recompute();
    partial void OnCustomDaysChanged(string value) => Recompute();
    partial void OnSelectedCycleChanged(CycleOption value) { OnPropertyChanged(nameof(ShowCustomDays)); Recompute(); }

    private void Recompute()
    {
        var baseCcy = _ledger.BaseCurrency;
        CurrentMonthlyText = Formatting.Money(_currentMonthly, baseCcy);
        CurrentYearlyText = Formatting.Money(_currentMonthly * 12m, baseCcy);
        MissingRateText = MissingRate.Note(_currentMissing);

        if (!decimal.TryParse(Amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amt) || amt < 0)
        {
            AddedMonthlyText = "—";
            NewMonthlyText = CurrentMonthlyText;
            NewYearlyText = CurrentYearlyText;
            DeltaText = "Enter a valid amount";
            CostPerUseText = "—";
            VerdictText = "";
            Verdict = WorthVerdict.Unknown;
            return;
        }

        var days = int.TryParse(CustomDays, NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) ? d : 30;
        var monthlyOwn = Normalization.MonthlyEquivalent(amt, SelectedCycle.Cycle, days <= 0 ? 30 : days);
        if (_rates.Table.TryConvert(monthlyOwn, Currency, baseCcy) is not { } monthlyBase)
        {
            MissingRateText = MissingRate.Note(_currentMissing.Append(MissingRate.Label(Currency)).Distinct().Order(StringComparer.Ordinal).ToList());
            AddedMonthlyText = MissingRate.Figure;
            NewMonthlyText = CurrentMonthlyText;
            NewYearlyText = CurrentYearlyText;
            DeltaText = $"{MissingRate.Label(Currency)} is not in the new total";
            CostPerUseText = MissingRate.Figure;
            VerdictText = "";
            Verdict = WorthVerdict.Unknown;
            return;
        }

        var newMonthly = _currentMonthly + monthlyBase;
        AddedMonthlyText = "+ " + Formatting.Money(monthlyBase, baseCcy);
        NewMonthlyText = Formatting.Money(newMonthly, baseCcy);
        NewYearlyText = Formatting.Money(newMonthly * 12m, baseCcy);
        DeltaText = $"+{Formatting.Money(monthlyBase, baseCcy)} / mo  ·  +{Formatting.Money(monthlyBase * 12m, baseCcy)} / yr";

        double.TryParse(UsesPerMonth, NumberStyles.Number, CultureInfo.InvariantCulture, out var uses);
        if (uses > 0)
        {
            var cpu = WorthIt.CostPerUse(monthlyBase, uses);
            CostPerUseText = Formatting.Money(cpu, baseCcy) + " per use";
            var verdict = WorthIt.Evaluate(monthlyBase, uses, _ledger.WorthThreshold);
            Verdict = verdict;
            VerdictText = verdict switch
            {
                WorthVerdict.Worth => "Worth it 👍",
                WorthVerdict.NotWorth => "Not worth it 👎",
                _ => "",
            };
        }
        else
        {
            CostPerUseText = "Set uses/month to judge worth";
            VerdictText = "";
            Verdict = WorthVerdict.Unknown;
        }
    }
}
