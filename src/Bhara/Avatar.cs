using System.Globalization;
using System.Windows.Media;

namespace Bhara;

/// <summary>A round avatar: the first letter of the name on a pastel colour picked from the tenant ID.</summary>
public sealed record Avatar(string Initial, Brush AvatarBg, Brush AvatarFg)
{
    private static readonly (string Bg, string Fg)[] LightPalette =
    [
        ("#DCEBFB", "#1A5FB4"),   // blue
        ("#FFF0CF", "#8A5A00"),   // amber
        ("#FBE0E6", "#A2324C"),   // pink
        ("#DDF3E4", "#16693A"),   // green
        ("#ECE4FB", "#6A3FA5"),   // violet
        ("#DDF1F1", "#11686A"),   // teal
    ];

    private static readonly (string Bg, string Fg)[] DarkPalette =
    [
        ("#1D3550", "#8CC8FF"),
        ("#45371A", "#FFD27A"),
        ("#4A2533", "#FFA3B8"),
        ("#1C3A27", "#86DB98"),
        ("#352B4D", "#C9B0FF"),
        ("#173B3C", "#7FDCDD"),
    ];

    /// <summary>Titles skipped when picking the initial, so "মোঃ আনোয়ার" shows "আ".</summary>
    private static readonly string[] Titles =
        ["মোঃ", "মো:", "মো.", "মোহাম্মদ", "মুহাম্মদ", "মোসাঃ", "মোছাঃ", "মিসেস", "জনাব", "ডাঃ", "ডা.", "Md.", "Md", "Mr.", "Mrs.", "Dr."];

    public static Avatar For(string id, string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        while (words.Count > 1 && Titles.Contains(words[0], StringComparer.OrdinalIgnoreCase)) words.RemoveAt(0);
        var trimmed = string.Join(' ', words);
        // The first "letter" as the reader sees it: in Bangla a letter can include a vowel sign (সু, রি).
        var initial = trimmed.Length == 0 ? "?" : StringInfo.GetNextTextElement(trimmed);
        var hash = 0;
        foreach (var c in id) hash = unchecked(hash * 31 + c);
        var palette = ThemeManager.IsDark ? DarkPalette : LightPalette;
        var (bg, fg) = palette[(hash & 0x7FFFFFFF) % palette.Length];
        return new Avatar(initial, StateBackgroundConverter.Brush(bg), StateBackgroundConverter.Brush(fg));
    }
}
