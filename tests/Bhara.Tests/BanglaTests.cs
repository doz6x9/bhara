using Bhara.Core;
using Bhara.Core.Models;

namespace Bhara.Tests;

public class BanglaTests
{
    [Theory]
    [InlineData(0, "৳০")]
    [InlineData(999, "৳৯৯৯")]
    [InlineData(1000, "৳১,০০০")]
    [InlineData(12000, "৳১২,০০০")]
    [InlineData(125000, "৳১,২৫,০০০")]
    [InlineData(10000000, "৳১,০০,০০,০০০")]
    [InlineData(-2000, "-৳২,০০০")]
    public void Money_uses_lakh_grouping_and_bangla_digits(long n, string expected) =>
        Assert.Equal(expected, Bangla.Money(n));

    [Theory]
    [InlineData(0, "শূন্য")]
    [InlineData(1, "এক")]
    [InlineData(19, "উনিশ")]
    [InlineData(29, "ঊনত্রিশ")]
    [InlineData(99, "নিরানব্বই")]
    [InlineData(100, "একশত")]
    [InlineData(101, "একশত এক")]
    [InlineData(1000, "এক হাজার")]
    [InlineData(12000, "বারো হাজার")]
    [InlineData(100000, "এক লক্ষ")]
    [InlineData(125500, "এক লক্ষ পঁচিশ হাজার পাঁচশত")]
    [InlineData(10000000, "এক কোটি")]
    [InlineData(1234567890, "একশত তেইশ কোটি পঁয়তাল্লিশ লক্ষ সাতষট্টি হাজার আটশত নব্বই")]
    public void Words(long n, string expected) => Assert.Equal(expected, Bangla.Words(n));

    [Theory]
    [InlineData("১২,০০০", 12000)]
    [InlineData("12000", 12000)]
    [InlineData("৳ 5,000", 5000)]
    [InlineData("৫০০০ টাকা", 5000)]
    [InlineData("1500.6", 1501)]
    public void Parses_numbers(string text, long expected)
    {
        Assert.True(Bangla.TryParseNumber(text, out var n));
        Assert.Equal(expected, n);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    public void Rejects_bad_numbers(string text) => Assert.False(Bangla.TryParseNumber(text, out _));

    [Theory]
    [InlineData("20/12/2026")]
    [InlineData("২০/১২/২০২৬")]
    [InlineData("20-12-2026")]
    [InlineData("2026-12-20")]
    public void Parses_dates(string text)
    {
        Assert.True(Bangla.TryParseDate(text, out var d));
        Assert.Equal(new DateOnly(2026, 12, 20), d);
    }

    [Fact]
    public void Formats_dates_months_and_receipts()
    {
        Assert.Equal("২০/১২/২০২৬", Bangla.Date(new DateOnly(2026, 12, 20)));
        Assert.Equal("ডিসেম্বর ২০২৬", Bangla.Month(new YearMonth(2026, 12)));
        Assert.Equal("০০০১২", Bangla.ReceiptNo(12));
    }

    [Theory]
    [InlineData("2026-12")]
    [InlineData("২০২৬-১২")]
    [InlineData("12/2026")]
    public void Parses_year_month(string text)
    {
        Assert.True(YearMonth.TryParse(text, out var ym));
        Assert.Equal(new YearMonth(2026, 12), ym);
    }

    [Fact]
    public void Year_month_arithmetic()
    {
        Assert.Equal(new YearMonth(2027, 1), new YearMonth(2026, 12).AddMonths(1));
        Assert.Equal(new YearMonth(2025, 12), new YearMonth(2026, 1).AddMonths(-1));
        Assert.Equal("2026-03", new YearMonth(2026, 3).ToString());
    }

    [Theory]
    [InlineData("name@example.com", true)]
    [InlineData("rahim.uddin@gmail.com", true)]
    [InlineData("no-at-sign", false)]
    [InlineData("a@b", false)]
    public void Email_check(string email, bool ok) => Assert.Equal(ok, Bangla.IsValidEmail(email));
}
