namespace Bhara.Core.Models;

/// <summary>Bangla words used for status and payment method, both on screen and in the Excel file.</summary>
public static class Labels
{
    public const string StatusActive = "আছেন";
    public const string StatusMovedOut = "চলে গেছেন";

    public static readonly IReadOnlyList<(PaymentMethod Method, string Label)> Methods =
    [
        (PaymentMethod.Cash, "হাতে নগদ"),
        (PaymentMethod.Bkash, "বিকাশ"),
        (PaymentMethod.Nagad, "নগদ-মোবাইল"),
        (PaymentMethod.Rocket, "রকেট"),
        (PaymentMethod.Bank, "ব্যাংক"),
        (PaymentMethod.Other, "অন্যান্য"),
    ];

    public static string Status(TenantStatus status) =>
        status == TenantStatus.MovedOut ? StatusMovedOut : StatusActive;

    public static TenantStatus ParseStatus(string? text)
    {
        var s = (text ?? "").Trim();
        return s.StartsWith("চলে গেছ", StringComparison.Ordinal) || s.Equals("moved out", StringComparison.OrdinalIgnoreCase)
            ? TenantStatus.MovedOut
            : TenantStatus.Active;
    }

    public static string Method(PaymentMethod method) =>
        Methods.First(m => m.Method == method).Label;

    /// <summary>Matches the Bangla label (or an English name). Anything unknown becomes "অন্যান্য".</summary>
    public static PaymentMethod ParseMethod(string? text)
    {
        var s = (text ?? "").Trim();
        if (s.Length == 0) return PaymentMethod.Cash;
        foreach (var (method, label) in Methods)
            if (string.Equals(s, label, StringComparison.Ordinal)) return method;

        return s.ToLowerInvariant() switch
        {
            "cash" or "নগদ টাকা" => PaymentMethod.Cash,
            "bkash" => PaymentMethod.Bkash,
            "nagad" or "নগদ (মোবাইল)" => PaymentMethod.Nagad,
            "rocket" => PaymentMethod.Rocket,
            "bank" or "ব্যাংক ট্রান্সফার" => PaymentMethod.Bank,
            _ => PaymentMethod.Other,
        };
    }
}
