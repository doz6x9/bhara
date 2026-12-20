using Bhara.Core;
using Bhara.Core.Models;

namespace Bhara.Tests;

public class RentCalculatorTests
{
    private static Tenant T(long rent = 10000, int startYear = 2026, int startMonth = 10) => new()
    {
        Id = "T001",
        Name = "রহিম",
        Rent = rent,
        Start = new DateOnly(startYear, startMonth, 5),
    };

    private static Payment P(int month, long amount, int year = 2026) => new()
    {
        TenantId = "T001",
        Month = new YearMonth(year, month),
        Amount = amount,
        PaidOn = new DateOnly(2026, 12, 1),
    };

    [Fact]
    public void Balance_counts_months_from_start_and_subtracts_payments()
    {
        var t = T();
        var payments = new List<Payment> { P(10, 10000), P(11, 4000) };
        // Oct, Nov, Dec = 30,000 due; 14,000 paid.
        Assert.Equal(16000, RentCalculator.Balance(t, payments, new YearMonth(2026, 12)));
        Assert.Equal(6000, RentCalculator.DueFor(t, payments, new YearMonth(2026, 11)));
    }

    [Fact]
    public void Overpaying_shows_as_advance()
    {
        var t = T(startMonth: 12);
        var payments = new List<Payment> { P(12, 12000) };
        var balance = RentCalculator.Balance(t, payments, new YearMonth(2026, 12));
        Assert.Equal(-2000, balance);
        Assert.Equal("অগ্রিম ৳২,০০০", RentCalculator.BalanceText(balance));
    }

    [Fact]
    public void Moved_out_tenant_stops_owing_after_move_out_month()
    {
        var t = T();
        t.Status = TenantStatus.MovedOut;
        t.MovedOut = new DateOnly(2026, 11, 30);
        // Oct + Nov only.
        Assert.Equal(20000, RentCalculator.Balance(t, [], new YearMonth(2027, 3)));
        Assert.False(RentCalculator.IsBillable(t, new YearMonth(2026, 12)));
    }

    [Fact]
    public void Before_start_nothing_is_owed()
    {
        var t = T(startMonth: 12);
        Assert.Equal(0, RentCalculator.Balance(t, [], new YearMonth(2026, 11)));
        Assert.False(RentCalculator.IsBillable(t, new YearMonth(2026, 11)));
    }

    [Fact]
    public void State_badges()
    {
        Assert.Equal(RentState.Paid, RentCalculator.State(10000, 10000));
        Assert.Equal(RentState.Partial, RentCalculator.State(10000, 1));
        Assert.Equal(RentState.Unpaid, RentCalculator.State(10000, 0));
        Assert.Equal(RentState.Paid, RentCalculator.State(0, 0));
    }

    [Fact]
    public void Suggests_oldest_unpaid_month()
    {
        var t = T();
        var payments = new List<Payment> { P(10, 10000), P(11, 5000) };
        Assert.Equal(new YearMonth(2026, 11), RentCalculator.SuggestMonth(t, payments, new YearMonth(2026, 12)));

        payments.Add(P(11, 5000));
        payments.Add(P(12, 10000));
        Assert.Equal(new YearMonth(2026, 12), RentCalculator.SuggestMonth(t, payments, new YearMonth(2026, 12)));
    }
}

public class ContractFillerTests
{
    [Fact]
    public void Fills_values_and_prints_blanks_for_empty_ones()
    {
        var t = new Tenant { Name = "রহিম উদ্দিন", Rent = 12000, Start = new DateOnly(2026, 1, 1) };
        var values = ContractFiller.Values(t, new Settings { LandlordName = "করিম" }, new DateOnly(2026, 12, 20));
        var text = ContractFiller.Fill("{বাড়িওয়ালার নাম} ও {ভাড়াটিয়ার নাম}, পিতা: {পিতার নাম}, ভাড়া {মাসিক ভাড়া} ({মাসিক ভাড়া কথায়}) {অজানা}", values);
        Assert.Equal("করিম ও রহিম উদ্দিন, পিতা: __________, ভাড়া ১২,০০০ (বারো হাজার) {অজানা}", text);
    }
}
