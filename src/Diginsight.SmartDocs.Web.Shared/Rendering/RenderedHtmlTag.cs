using System.Text.RegularExpressions;
using Markdig.Helpers;

namespace Diginsight.SmartDocs.Web.Shared.Rendering;

/// <summary>One tag in rendered HTML. Keep offsets so URL edits don't reserialize the surrounding markup.</summary>
internal readonly record struct RenderedHtmlTag(int Start, string Text, string Name, bool Closing)
{
    private static readonly Regex AttributePattern = new(
        """(?<name>[^\s=/>]+)(?:\s*=\s*(?:"(?<v>[^"]*)"|'(?<v>[^']*)'|(?<v>[^\s>]+)))?""",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public MatchCollection Attributes => AttributePattern.Matches(Text, 1 + Name.Length);

    public Group? Attribute(string name) => Attributes
        .FirstOrDefault(m => m.Groups["name"].Value.Equals(name, StringComparison.OrdinalIgnoreCase))?.Groups["v"];

    public static bool TryRead(string html, ref int at, out RenderedHtmlTag tag)
    {
        tag = new(at, string.Empty, string.Empty, false);
        if (html.AsSpan(at).StartsWith("<!--", StringComparison.Ordinal))
        {
            int end = html.IndexOf("-->", at + 4, StringComparison.Ordinal);
            at = end < 0 ? html.Length : end + 3;
            return true;
        }

        var slice = new StringSlice(html, at, html.Length - 1);
        if (!HtmlHelper.TryParseHtmlTag(ref slice, out string? text)) return false;
        int start = at;
        at = slice.Start;
        if (text[1] is '!' or '?') return true;
        bool closing = text[1] == '/';
        int first = closing ? 2 : 1, endName = first;
        while (endName < text.Length && !char.IsWhiteSpace(text[endName]) && text[endName] is not '/' and not '>') endName++;
        string name = text[first..endName].ToLowerInvariant();
        tag = new(start, text, name, closing);

        // In raw-text elements even strings that look like HTML tags are not elements.
        if (!closing && name is "script" or "style" or "textarea" or "title")
        {
            int end = at;
            while ((end = html.IndexOf("</" + name, end, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                var close = new StringSlice(html, end, html.Length - 1);
                int delimiter = end + 2 + name.Length;
                if (delimiter < html.Length && (html[delimiter] == '>' || char.IsWhiteSpace(html[delimiter])) &&
                    HtmlHelper.TryParseHtmlTag(ref close, out _)) { end = close.Start; break; }
                end += 2;
            }
            at = end < 0 ? html.Length : end;
        }
        return true;
    }
}
