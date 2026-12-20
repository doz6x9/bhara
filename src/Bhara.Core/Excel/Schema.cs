namespace Bhara.Core.Excel;

public enum ColType { Text, Number, Date, Month }

/// <summary>One column: an internal key, the Bangla header in row 1, the width for a new file, and its type.</summary>
public sealed record Col(string Key, string Header, double Width, ColType Type = ColType.Text, bool Required = false);

/// <summary>The Excel file layout (technical design §6.1). Columns are found by header text, not position.</summary>
public static class Schema
{
    public const string FileName = "ভাড়ার-হিসাব.xlsx";

    public const string TenantsSheet = "ভাড়াটিয়া";
    public const string PaymentsSheet = "পেমেন্ট";
    public const string SettingsSheet = "সেটিংস";
    public const string ContractSheet = "চুক্তিপত্র";

    public static readonly Col[] TenantCols =
    [
        new("id", "আইডি", 9, Required: true),
        new("name", "নাম", 24, Required: true),
        new("father", "পিতার নাম", 22),
        new("mother", "মাতার নাম", 22),
        new("phone", "ফোন", 16),
        new("email", "ইমেইল", 26),
        new("nid", "এনআইডি নম্বর", 20),
        new("unit", "ফ্ল্যাট/ইউনিট", 14),
        new("rent", "মাসিক ভাড়া", 13, ColType.Number, Required: true),
        new("deposit", "জামানত", 12, ColType.Number),
        new("start", "শুরুর তারিখ", 14, ColType.Date, Required: true),
        new("address", "স্থায়ী ঠিকানা", 34),
        new("status", "অবস্থা", 12),
        new("movedOut", "চলে যাওয়ার তারিখ", 17, ColType.Date),
        new("note", "নোট", 30),
    ];

    public static readonly Col[] PaymentCols =
    [
        new("receipt", "রসিদ নং", 10, ColType.Number, Required: true),
        new("tenantId", "ভাড়াটিয়া আইডি", 14, Required: true),
        new("tenantName", "ভাড়াটিয়ার নাম", 24),
        new("month", "ভাড়ার মাস", 12, ColType.Month, Required: true),
        new("amount", "টাকার পরিমাণ", 14, ColType.Number, Required: true),
        new("paidOn", "জমার তারিখ", 14, ColType.Date, Required: true),
        new("method", "মাধ্যম", 16),
        new("note", "নোট", 30),
    ];

    public static readonly Col[] SettingsCols =
    [
        new("key", "বিষয়", 28, Required: true),
        new("value", "তথ্য", 60, Required: true),
    ];

    public static readonly Col[] ContractCols =
    [
        new("text", "অনুচ্ছেদ", 120, Required: true),
    ];

    /// <summary>Rows of the settings sheet: internal key and the Bangla label in column "বিষয়".</summary>
    public static readonly IReadOnlyList<(string Key, string Label)> SettingRows =
    [
        ("landlordName", "বাড়িওয়ালার নাম"),
        ("landlordPhone", "বাড়িওয়ালার ফোন"),
        ("houseName", "বাড়ির নাম"),
        ("houseAddress", "বাড়ির ঠিকানা"),
        ("nextReceipt", "পরবর্তী রসিদ নং"),
    ];
}
