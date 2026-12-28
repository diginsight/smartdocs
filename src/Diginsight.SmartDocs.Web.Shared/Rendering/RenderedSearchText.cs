using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Diginsight.SmartDocs.Web.Shared.Rendering;

public sealed record SearchPassage(string? Anchor, string? Heading, string Body);

/// <summary>Search projection of the actual rendered page, whether just rendered or read from a verified artifact.</summary>
public sealed record RenderedSearchText(string? FirstHeading, IReadOnlyList<SearchPassage> Passages)
{
    private sealed record Part(string? Anchor, StringBuilder Heading, StringBuilder Body);

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    public static RenderedSearchText Extract(RenderedPage page, string? declaredTitle = null, int skipPrefix = 0)
    {
        string html = page.Html;
        var toc = page.Toc.Select(h => (h.Level, h.Id)).ToHashSet();
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        var firstH1 = new StringBuilder();
        var parts = new List<Part> { new(null, new(), new()) };
        StringBuilder target = parts[0].Body;
        string? capturing = null, suppressed = null;
        int suppressionDepth = 0;
        bool tookH1 = false;

        for (int at = 0; at < html.Length;)
        {
            if (html[at] != '<')
            {
                int end = html.IndexOf('<', at);
                if (end < 0) end = html.Length;
                if (suppressed is null && end > skipPrefix) target.Append(WebUtility.HtmlDecode(html[Math.Max(at, skipPrefix)..end]));
                at = end;
                continue;
            }

            bool omitContent = at < skipPrefix;
            if (!RenderedHtmlTag.TryRead(html, ref at, out var tag))
            {
                if (suppressed is null && !omitContent) target.Append('<');
                at++;
                continue;
            }

            if (tag.Name.Length == 0) continue;
            bool closing = tag.Closing;
            string name = tag.Name;
            bool block = name is "p" or "br" or "li" or "ul" or "ol" or "dt" or "dd" or "blockquote"
                or "div" or "section" or "tr" or "td" or "th" or "pre" or "hr" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6";
            string? id = null, alt = null;
            bool hidden = name is "nav" or "template" or "noscript" or "svg";
            if (!closing)
            {
                foreach (Match attr in tag.Attributes)
                {
                    string value = WebUtility.HtmlDecode(attr.Groups["v"].Value);
                    switch (attr.Groups["name"].Value.ToLowerInvariant())
                    {
                        case "id": id ??= value; break;
                        case "alt": alt ??= value; break;
                        case "hidden": hidden = true; break;
                        case "aria-hidden" when value.Equals("true", StringComparison.OrdinalIgnoreCase): hidden = true; break;
                        case "class" when value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                            .Contains("mermaid", StringComparer.OrdinalIgnoreCase): hidden = true; break;
                    }
                }
                if (id is not null) ids[id] = ids.GetValueOrDefault(id) + 1;
                if (name is "script" or "style" or "textarea" or "title") continue;
            }

            if (suppressed is not null)
            {
                if (name == suppressed)
                {
                    if (!closing && !tag.Text.EndsWith("/>", StringComparison.Ordinal)) suppressionDepth++;
                    else if (closing && --suppressionDepth == 0) suppressed = null;
                }
                continue;
            }
            if (!closing && hidden)
            {
                if (!tag.Text.EndsWith("/>", StringComparison.Ordinal) && name is not ("img" or "input" or "br" or "hr" or "link" or "meta" or "source" or "wbr"))
                {
                    suppressed = name;
                    suppressionDepth = 1;
                }
                continue;
            }

            if (omitContent) continue; // IDs in omitted front matter still count when checking fragment uniqueness.
            if (closing && capturing == name)
            {
                capturing = null;
                target = parts[^1].Body;
                if (name == "h1" && !string.IsNullOrWhiteSpace(declaredTitle) &&
                    !string.Equals(Clean(firstH1), declaredTitle.Trim(), StringComparison.OrdinalIgnoreCase))
                    target.Append(' ').Append(firstH1);
            }
            else if (!closing && name == "h1" && !tookH1)
            {
                tookH1 = true;
                capturing = name;
                target = firstH1; // The article title has its own posting; don't repeat its H1 as body.
            }
            else if (!closing && name is "h2" or "h3" && id is { Length: > 0 } && toc.Contains((name[1] - '0', id)))
            {
                var next = new Part(id, new(), new());
                parts.Add(next);
                capturing = name;
                target = next.Heading;
            }
            if (block) target.Append(' ');
            if (!closing && name == "img" && alt is not null) target.Append(alt);
        }

        var result = new List<SearchPassage>();
        Part current = parts[0];
        foreach (Part next in parts.Skip(1))
        {
            // Authored duplicate IDs (including IDs on non-headings) are not usable fragments.
            if (ids[next.Anchor!] != 1)
            {
                current.Body.Append(' ').Append(next.Heading).Append(' ').Append(next.Body);
                continue;
            }
            Finish(current);
            current = next;
        }
        Finish(current);
        return new(Clean(firstH1), result);

        void Finish(Part part) => result.Add(new(part.Anchor, Clean(part.Heading), Clean(part.Body) ?? ""));
        static string? Clean(StringBuilder text) => Whitespace.Replace(text.ToString(), " ").Trim() is { Length: > 0 } s ? s : null;
    }
}
