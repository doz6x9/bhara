using System.Globalization;
using System.Windows.Media;

namespace Bhara;

/// <summary>A round avatar: the first letter of the name on a pastel colour picked from the tenant ID.</summary>
public sealed record Avatar(string Initial, Brush AvatarBg, Brush AvatarFg)
{
    private static readonly (string Bg, string Fg)[] Palette =
    [
        ("#DDF1EE", "#136760"),   // teal
        ("#FFF1C9", "#7A5A00"),   // yellow
        ("#FBE0E6", "#A2324C"),   // pink
        ("#DFE9FB", "#2B57A6"),   // blue
        ("#EDE3FA", "#6A3FA5"),   // violet
        ("#E2F3DC", "#3C7A27"),   // green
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
        var (bg, fg) = Palette[(hash & 0x7FFFFFFF) % Palette.Length];
        return new Avatar(initial, StateBackgroundConverter.Brush(bg), StateBackgroundConverter.Brush(fg));
    }
}
