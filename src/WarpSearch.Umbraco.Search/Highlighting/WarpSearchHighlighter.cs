using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Search.Core.Models.Searching;

namespace WarpSearch.Umbraco.Search.Highlighting;

/// <summary>
/// Renders highlight fragments as safe HTML: every piece of text is HTML-encoded and the only elements in the output
/// are the <c>&lt;mark&gt;</c> elements created here. Use it for every fragment; a fragment is never HTML by itself.
/// </summary>
public static class WarpSearchHighlighter
{
    private const string PreTag = "<mark>";
    private const string PostTag = "</mark>";

    // encodes markup characters and quotes but keeps letters of every script readable
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    /// <summary>
    /// Renders a fragment. Outside a mark only <c>&lt;mark&gt;</c> opens one and inside only <c>&lt;/mark&gt;</c>
    /// closes it; any other occurrence of either is text. An unclosed mark ends with the fragment.
    /// </summary>
    public static HtmlString ToHtml(string? fragment)
    {
        if (string.IsNullOrEmpty(fragment))
        {
            return HtmlString.Empty;
        }

        var html = new StringBuilder();
        var inside = false;
        var position = 0;
        while (true)
        {
            var tag = inside ? PostTag : PreTag;
            var next = fragment.IndexOf(tag, position, StringComparison.Ordinal);
            var text = fragment[position..(next < 0 ? fragment.Length : next)];
            if (text.Length > 0)
            {
                html.Append(inside ? PreTag : string.Empty)
                    .Append(Encoder.Encode(text))
                    .Append(inside ? PostTag : string.Empty);
            }

            if (next < 0)
            {
                return new HtmlString(html.ToString());
            }

            position = next + tag.Length;
            inside = inside is false;
        }
    }

    /// <summary>
    /// HTML-encodes plain text, such as a title without a highlight.
    /// </summary>
    public static HtmlString Encode(string? text)
        => string.IsNullOrEmpty(text) ? HtmlString.Empty : new HtmlString(Encoder.Encode(text));

    extension(Document document)
    {
        /// <summary>
        /// The highlight fragments of a WarpSearch result, or null when the search was not highlighted or no
        /// highlighted field matched. The fragments are raw: render them with <see cref="WarpSearchHighlighter"/>.
        /// </summary>
        public WarpSearchHighlight? Highlight => (document as HighlightedDocument)?.Highlight;

        /// <summary>
        /// The highlighted title as safe HTML, or the given plain title, encoded, when the title did not match.
        /// </summary>
        public HtmlString HighlightedTitle(string? title)
            => document.Highlight?.Title is { } fragment ? ToHtml(fragment) : Encode(title);

        /// <summary>
        /// The snippet as safe HTML, or null when the snippet field did not match. There is no fallback to the full
        /// text, and a snippet may start or end mid-sentence.
        /// </summary>
        public HtmlString? HighlightedSnippet()
            => document.Highlight?.Snippet is { } fragment ? ToHtml(fragment) : null;
    }
}
