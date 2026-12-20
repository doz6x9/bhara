using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Bhara.Core.Models;

namespace Bhara.Core;

/// <summary>Bangla digits, Taka amounts, dates, month names and numbers in words.</summary>
public static class Bangla
{
    private const string Digits = "০১২৩৪৫৬৭৮৯";

    private static readonly string[] MonthNames =
    [
        "জানুয়ারি", "ফেব্রুয়ারি", "মার্চ", "এপ্রিল", "মে", "জুন",
        "জুলাই", "আগস্ট", "সেপ্টেম্বর", "অক্টোবর", "নভেম্বর", "ডিসেম্বর",
    ];

    /// <summary>Bangla words for 0–99. Bangla has a separate word for every number up to 99.</summary>
    private static readonly string[] Words0To99 =
    [
        "শূন্য", "এক", "দুই", "তিন", "চার", "পাঁচ", "ছয়", "সাত", "আট", "নয়",
        "দশ", "এগারো", "বারো", "তেরো", "চৌদ্দ", "পনেরো", "ষোলো", "সতেরো", "আঠারো", "উনিশ",
        "বিশ", "একুশ", "বাইশ", "তেইশ", "চব্বিশ", "পঁচিশ", "ছাব্বিশ", "সাতাশ", "আটাশ", "ঊনত্রিশ",
        "ত্রিশ", "একত্রিশ", "বত্রিশ", "তেত্রিশ", "চৌত্রিশ", "পঁয়ত্রিশ", "ছত্রিশ", "সাঁইত্রিশ", "আটত্রিশ", "ঊনচল্লিশ",
        "চল্লিশ", "একচল্লিশ", "বিয়াল্লিশ", "তেতাল্লিশ", "চুয়াল্লিশ", "পঁয়তাল্লিশ", "ছেচল্লিশ", "সাতচল্লিশ", "আটচল্লিশ", "ঊনপঞ্চাশ",
        "পঞ্চাশ", "একান্ন", "বাহান্ন", "তিপ্পান্ন", "চুয়ান্ন", "পঞ্চান্ন", "ছাপ্পান্ন", "সাতান্ন", "আটান্ন", "ঊনষাট",
        "ষাট", "একষট্টি", "বাষট্টি", "তেষট্টি", "চৌষট্টি", "পঁয়ষট্টি", "ছেষট্টি", "সাতষট্টি", "আটষট্টি", "ঊনসত্তর",
        "সত্তর", "একাত্তর", "বাহাত্তর", "তিয়াত্তর", "চুয়াত্তর", "পঁচাত্তর", "ছিয়াত্তর", "সাতাত্তর", "আটাত্তর", "ঊনআশি",
        "আশি", "একাশি", "বিরাশি", "তিরাশি", "চুরাশি", "পঁচাশি", "ছিয়াশি", "সাতাশি", "অষ্টাশি", "ঊননব্বই",
        "নব্বই", "একানব্বই", "বিরানব্বই", "তিরানব্বই", "চুরানব্বই", "পঁচানব্বই", "ছিয়ানব্বই", "সাতানব্বই", "আটানব্বই", "নিরানব্বই",
    ];

    public static string ToBanglaDigits(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text) sb.Append(c is >= '0' and <= '9' ? Digits[c - '0'] : c);
        return sb.ToString();
    }

    public static string ToBanglaDigits(long number) => ToBanglaDigits(number.ToString(CultureInfo.InvariantCulture));

    public static string ToLatinDigits(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            var i = Digits.IndexOf(c);
            sb.Append(i >= 0 ? (char)('0' + i) : c);
        }
        return sb.ToString();
    }

    /// <summary>125000 → "১,২৫,০০০" (lakh grouping: last three digits, then pairs).</summary>
    public static string Number(long n)
    {
        var negative = n < 0;
        var s = Math.Abs(n).ToString(CultureInfo.InvariantCulture);
        if (s.Length > 3)
        {
            var last3 = s[^3..];
            var rest = s[..^3];
            var parts = new List<string>();
            while (rest.Length > 2)
            {
                parts.Insert(0, rest[^2..]);
                rest = rest[..^2];
            }
            if (rest.Length > 0) parts.Insert(0, rest);
            s = string.Join(",", parts) + "," + last3;
        }
        return ToBanglaDigits((negative ? "-" : "") + s);
    }

    /// <summary>125000 → "৳১,২৫,০০০".</summary>
    public static string Money(long n) => n < 0 ? "-৳" + Number(-n) : "৳" + Number(n);

    /// <summary>2026-12-20 → "২০/১২/২০২৬".</summary>
    public static string Date(DateOnly date) =>
        ToBanglaDigits(date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));

    public static string Date(DateOnly? date) => date is { } d ? Date(d) : "—";

    public static string MonthName(int month) => MonthNames[month - 1];

    /// <summary>2026-12 → "ডিসেম্বর ২০২৬".</summary>
    public static string Month(YearMonth ym) => $"{MonthNames[ym.Month - 1]} {ToBanglaDigits(ym.Year)}";

    /// <summary>12 → "০০০১২".</summary>
    public static string ReceiptNo(int n) => ToBanglaDigits(n.ToString("D5", CultureInfo.InvariantCulture));

    /// <summary>125500 → "এক লক্ষ পঁচিশ হাজার পাঁচশত". Uses কোটি, লক্ষ, হাজার, শত.</summary>
    public static string Words(long n)
    {
        if (n < 0) return "ঋণাত্মক " + Words(-n);
        if (n == 0) return Words0To99[0];

        var parts = new List<string>();
        var crore = n / 10_000_000;
        n %= 10_000_000;
        if (crore > 0) parts.Add(Words(crore) + " কোটি");

        var lakh = n / 100_000;
        n %= 100_000;
        if (lakh > 0) parts.Add(Words0To99[lakh] + " লক্ষ");

        var thousand = n / 1000;
        n %= 1000;
        if (thousand > 0) parts.Add(Words0To99[thousand] + " হাজার");

        var hundred = n / 100;
        n %= 100;
        if (hundred > 0) parts.Add(Words0To99[hundred] + "শত");

        if (n > 0) parts.Add(Words0To99[n]);
        return string.Join(" ", parts);
    }

    /// <summary>Reads "১২,০০০", "12000", "৳ 5,000" or "5000 টাকা". Decimals are rounded to whole Taka.</summary>
    public static bool TryParseNumber(string? text, out long value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = ToLatinDigits(text)
            .Replace("টাকা", "", StringComparison.Ordinal)
            .Replace("৳", "", StringComparison.Ordinal)
            .Replace(",", "", StringComparison.Ordinal)
            .Replace(" ", "", StringComparison.Ordinal)
            .Trim();
        if (long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) return true;
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
        {
            value = (long)Math.Round(d, MidpointRounding.AwayFromZero);
            return true;
        }
        return false;
    }

    private static readonly string[] DateFormats =
    [
        "d/M/yyyy", "dd/MM/yyyy", "d-M-yyyy", "dd-MM-yyyy", "d.M.yyyy",
        "yyyy-M-d", "yyyy-MM-dd", "yyyy/M/d",
    ];

    /// <summary>Reads "20/12/2026", "20-12-2026" or "2026-12-20", in English or Bangla digits.</summary>
    public static bool TryParseDate(string? text, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return DateOnly.TryParseExact(ToLatinDigits(text.Trim()), DateFormats,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
}
