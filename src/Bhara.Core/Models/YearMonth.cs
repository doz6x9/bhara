using System.Globalization;
using System.Text.RegularExpressions;

namespace Bhara.Core.Models;

/// <summary>A calendar month, for example 2026-12. Rent is counted per month.</summary>
public readonly record struct YearMonth(int Year, int Month) : IComparable<YearMonth>
{
    /// <summary>Months since year 0; makes comparing and adding months simple.</summary>
    public int Index => Year * 12 + (Month - 1);

    public static YearMonth FromIndex(int index) => new(index / 12, index % 12 + 1);
    public static YearMonth From(DateOnly date) => new(date.Year, date.Month);
    public static YearMonth From(DateTime date) => new(date.Year, date.Month);
    public static YearMonth Current => From(DateTime.Today);

    public YearMonth AddMonths(int months) => FromIndex(Index + months);
    public DateOnly FirstDay => new(Year, Month, 1);

    public int CompareTo(YearMonth other) => Index.CompareTo(other.Index);
    public static bool operator <(YearMonth a, YearMonth b) => a.Index < b.Index;
    public static bool operator >(YearMonth a, YearMonth b) => a.Index > b.Index;
    public static bool operator <=(YearMonth a, YearMonth b) => a.Index <= b.Index;
    public static bool operator >=(YearMonth a, YearMonth b) => a.Index >= b.Index;
    public static YearMonth Min(YearMonth a, YearMonth b) => a <= b ? a : b;
    public static YearMonth Max(YearMonth a, YearMonth b) => a >= b ? a : b;

    /// <summary>Stored in Excel as "2026-12".</summary>
    public override string ToString() => $"{Year.ToString("D4", CultureInfo.InvariantCulture)}-{Month.ToString("D2", CultureInfo.InvariantCulture)}";

    /// <summary>Accepts "2026-12", "2026/12", "12/2026" or "12-2026", in English or Bangla digits.</summary>
    public static bool TryParse(string? text, out YearMonth value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = Bangla.ToLatinDigits(text.Trim());

        int year, month;
        var m = Regex.Match(s, @"^(\d{4})\s*[-/.]\s*(\d{1,2})$");
        if (m.Success)
        {
            year = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            month = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        }
        else
        {
            m = Regex.Match(s, @"^(\d{1,2})\s*[-/.]\s*(\d{4})$");
            if (!m.Success) return false;
            month = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            year = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        }

        if (month is < 1 or > 12 || year is < 1900 or > 2200) return false;
        value = new YearMonth(year, month);
        return true;
    }
}
