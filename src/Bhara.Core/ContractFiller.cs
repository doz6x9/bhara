using System.Text.RegularExpressions;
using Bhara.Core.Models;

namespace Bhara.Core;

/// <summary>Fills the {placeholders} in the contract text (functional spec §5).</summary>
public static class ContractFiller
{
    /// <summary>Printed where a value is empty, so it can be filled in by hand.</summary>
    public const string Blank = "__________";

    public const string Title = "বাড়ি ভাড়ার চুক্তিপত্র";

    public static readonly IReadOnlyList<string> Placeholders =
    [
        "বাড়িওয়ালার নাম", "বাড়িওয়ালার ফোন", "বাড়ির নাম", "বাড়ির ঠিকানা",
        "ভাড়াটিয়ার নাম", "পিতার নাম", "মাতার নাম", "ভাড়াটিয়ার ফোন", "ইমেইল", "এনআইডি", "স্থায়ী ঠিকানা", "ফ্ল্যাট",
        "মাসিক ভাড়া", "মাসিক ভাড়া কথায়", "জামানত", "জামানত কথায়", "শুরুর তারিখ", "আজকের তারিখ",
    ];

    /// <summary>The sample contract a new Excel file starts with. Not legal advice; the landlord edits it in Settings.</summary>
    public static readonly IReadOnlyList<string> DefaultParagraphs =
    [
        "এই চুক্তিপত্র {আজকের তারিখ} তারিখে বাড়িওয়ালা {বাড়িওয়ালার নাম} (ফোন: {বাড়িওয়ালার ফোন}) এবং ভাড়াটিয়া {ভাড়াটিয়ার নাম}, পিতা: {পিতার নাম}, মাতা: {মাতার নাম} (এনআইডি: {এনআইডি}, ফোন: {ভাড়াটিয়ার ফোন}, স্থায়ী ঠিকানা: {স্থায়ী ঠিকানা})-এর মধ্যে সম্পাদিত হলো।",
        "১. ভাড়ার সম্পত্তি: {বাড়ির নাম}, {বাড়ির ঠিকানা}-এর {ফ্ল্যাট} নম্বর ফ্ল্যাট/ইউনিট।",
        "২. চুক্তির মেয়াদ: {শুরুর তারিখ} তারিখ থেকে এই চুক্তি কার্যকর হবে।",
        "৩. মাসিক ভাড়া: {মাসিক ভাড়া} টাকা (কথায়: {মাসিক ভাড়া কথায়} টাকা মাত্র)। প্রতি মাসের ভাড়া সেই মাসের ১০ তারিখের মধ্যে পরিশোধ করতে হবে।",
        "৪. জামানত: ভাড়াটিয়া {জামানত} টাকা (কথায়: {জামানত কথায়} টাকা মাত্র) জামানত হিসেবে প্রদান করেছেন, যা বাসা ছাড়ার সময় বকেয়া ও ক্ষয়ক্ষতি সমন্বয় করে ফেরত দেওয়া হবে।",
        "৫. বিদ্যুৎ, গ্যাস ও পানির বিল ভাড়াটিয়া নিজে পরিশোধ করবেন।",
        "৬. বাড়িওয়ালার লিখিত অনুমতি ছাড়া ভাড়াটিয়া বাসার কোনো কাঠামোগত পরিবর্তন করতে বা অন্য কাউকে সাবলেট দিতে পারবেন না।",
        "৭. বাসা ছাড়তে চাইলে যেকোনো পক্ষকে কমপক্ষে দুই মাস আগে লিখিত নোটিশ দিতে হবে।",
        "৮. ভাড়াটিয়া বাসা পরিষ্কার-পরিচ্ছন্ন রাখবেন এবং কোনো অবৈধ কাজে বাসা ব্যবহার করবেন না।",
        "উপরোক্ত শর্তাবলি পড়ে ও বুঝে উভয় পক্ষ স্বেচ্ছায় এই চুক্তিপত্রে স্বাক্ষর করলেন।",
    ];

    public static Dictionary<string, string> Values(Tenant t, Settings s, DateOnly today) => new()
    {
        ["বাড়িওয়ালার নাম"] = s.LandlordName,
        ["বাড়িওয়ালার ফোন"] = s.LandlordPhone,
        ["বাড়ির নাম"] = s.HouseName,
        ["বাড়ির ঠিকানা"] = s.HouseAddress,
        ["ভাড়াটিয়ার নাম"] = t.Name,
        ["পিতার নাম"] = t.FatherName,
        ["মাতার নাম"] = t.MotherName,
        ["ভাড়াটিয়ার ফোন"] = t.Phone,
        ["ইমেইল"] = t.Email,
        ["এনআইডি"] = t.Nid,
        ["স্থায়ী ঠিকানা"] = t.Address,
        ["ফ্ল্যাট"] = t.Unit,
        ["মাসিক ভাড়া"] = Bangla.Number(t.Rent),
        ["মাসিক ভাড়া কথায়"] = Bangla.Words(t.Rent),
        ["জামানত"] = t.Deposit > 0 ? Bangla.Number(t.Deposit) : "",
        ["জামানত কথায়"] = t.Deposit > 0 ? Bangla.Words(t.Deposit) : "",
        ["শুরুর তারিখ"] = Bangla.Date(t.Start),
        ["আজকের তারিখ"] = Bangla.Date(today),
    };

    /// <summary>Replaces each {name} with its value; empty values become a blank line. Unknown names are left as they are.</summary>
    public static string Fill(string template, IReadOnlyDictionary<string, string> values) =>
        Regex.Replace(template, @"\{([^{}]+)\}", m =>
            values.TryGetValue(m.Groups[1].Value.Trim(), out var v)
                ? (string.IsNullOrWhiteSpace(v) ? Blank : v.Trim())
                : m.Value);

    /// <summary>The contract paragraphs to print, falling back to the sample if the sheet is empty.</summary>
    public static IReadOnlyList<string> Paragraphs(Book book) =>
        book.Contract.Count > 0 ? book.Contract : DefaultParagraphs;
}
