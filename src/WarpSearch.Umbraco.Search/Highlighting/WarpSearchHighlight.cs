using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Search.Core.Models.Searching;

namespace WarpSearch.Umbraco.Search.Highlighting;

/// <summary>
/// The highlight fragments of a search hit. Fragments are raw, untrusted source text with <c>&lt;mark&gt;</c> tags
/// added: never output them as HTML. Render them with <see cref="WarpSearchHighlighter"/>, or with
/// <c>document.HighlightedTitle(...)</c> and <c>document.HighlightedSnippet()</c>.
/// </summary>
/// <param name="Title">The whole title with every match marked, when the title matched.</param>
/// <param name="Snippet">One fragment of the snippet field around the matches, when it matched.</param>
/// <param name="Fields">Every fragment by WarpSearch field name.</param>
public sealed record WarpSearchHighlight(string? Title, string? Snippet, IReadOnlyDictionary<string, string[]> Fields);

/// <summary>
/// A search result document that carries highlight fragments. Read them with the <c>Highlight</c> extension property.
/// </summary>
internal sealed record HighlightedDocument(Guid Id, UmbracoObjectTypes ObjectType, WarpSearchHighlight Highlight)
    : Document(Id, ObjectType);
