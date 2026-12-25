using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Diginsight.SmartDocs.Web.Shared.Search;

/// <summary>A bounded FTS5 expression made exclusively of quoted words; never accept MATCH syntax from a caller.</summary>
public sealed record SearchExpression
{
    public string Match { get; }
    public string Exact { get; }
    private SearchExpression(string match, string exact) => (Match, Exact) = (match, exact);

    public static bool TryParse(string? text, [NotNullWhen(true)] out SearchExpression? expression)
    {
        expression = null;
        if (text is null || text.Length > 128 || text.Trim().Length < 2) return false;
        var clauses = new List<string>();
        var exact = new List<string>();
        string[] segments = text.Split('"');
        for (int i = 0; i < segments.Length; i++)
        {
            string[] words = SearchWords.Tokens(segments[i]).ToArray();
            if (words.Length == 0) continue;
            if (exact.Count + words.Length > 8) return false;
            exact.AddRange(words.Select(SearchWords.ExactWord));
            if ((i & 1) != 0)
            {
                clauses.Add(Clause(words, false)); // A quoted phrase is never implicitly a prefix.
            }
            else
            {
                for (int w = 0; w < words.Length; w++)
                    clauses.Add(Clause([words[w]], i == segments.Length - 1 && w == words.Length - 1 && !char.IsWhiteSpace(text[^1])));
            }
        }
        if (clauses.Count == 0) return false;
        expression = new(string.Join(" AND ", clauses), string.Join(' ', exact));
        return true;
    }

    private static string Clause(string[] words, bool prefix)
    {
        // Preserve authored spellings in passages. A technical term has two equivalent indexed
        // spellings, including inside a phrase; eight input tokens bound the expansion to 256.
        IEnumerable<string> phrases = [string.Empty];
        foreach (string word in words)
        {
            string[] variants = SearchWords.ExactWord(word) switch
            {
                "dotnet" => ["\uE000net", "dotnet"],
                "csharp" => ["c#", "csharp"],
                _ => [word],
            };
            phrases = phrases.SelectMany(p => variants.Select(v => p.Length == 0 ? v : p + " " + v));
        }
        string[] literals = phrases.Select(p => "\"" + p + "\"" + (prefix ? "*" : "")).ToArray();
        return literals.Length == 1 ? literals[0] : "(" + string.Join(" OR ", literals) + ")";
    }
}

public static class SearchWords
{
    // unicode61 splits a dot from its word. A private-use token character distinguishes the
    // platform from an ordinary "net"; SQL restores the original dot in the displayed passage.
    private static readonly Regex DotNet = new(@"(?<![\p{L}\p{N}_])\.net(?![\p{L}\p{N}_])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string ForPostings(string text) =>
        DotNet.Replace(text, m => "\uE000" + m.Value[1..]);

    public static string ExactText(string text) => string.Join(' ', Tokens(text).Select(ExactWord));

    internal static string ExactWord(string word) => word switch
    {
        "\uE000net" => "dotnet",
        "c#" => "csharp",
        _ => Fold(word),
    };

    private static string Fold(string word)
    {
        var folded = new StringBuilder();
        foreach (Rune r in word.Normalize(NormalizationForm.FormD).EnumerateRunes())
            if (Rune.GetUnicodeCategory(r) != UnicodeCategory.NonSpacingMark) folded.Append(r);
        return folded.ToString().Normalize(NormalizationForm.FormC);
    }

    internal static IEnumerable<string> Tokens(string text)
    {
        var word = new StringBuilder();
        bool hasLetterOrNumber = false;
        // Enumerate scalar values (not chars), including supplementary-plane letters/identifiers.
        foreach (Rune rune in ForPostings(text).EnumerateRunes())
        {
            UnicodeCategory category = Rune.GetUnicodeCategory(rune);
            if (Rune.IsLetterOrDigit(rune) || category is UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber ||
                rune.Value is '_' or '#' or 0xE000)
            {
                word.Append(Rune.ToLowerInvariant(rune));
                hasLetterOrNumber |= rune.Value is not ('_' or '#' or 0xE000);
            }
            else if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark)
            {
                if (word.Length > 0) word.Append(rune);
            }
            else
            {
                if (hasLetterOrNumber) yield return word.ToString().Normalize(NormalizationForm.FormC);
                word.Clear();
                hasLetterOrNumber = false;
            }
        }
        if (hasLetterOrNumber) yield return word.ToString().Normalize(NormalizationForm.FormC);
    }
}
