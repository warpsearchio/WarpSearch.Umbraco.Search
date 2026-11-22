namespace WarpSearch.Umbraco.Search.Configuration;

/// <summary>
/// Highlighting of free-text searches: the whole title with every match marked, and one snippet of a body field
/// around the matches. Browse searches (no free text) are never highlighted.
/// </summary>
public sealed class HighlightOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The Umbraco field whose text is the title, highlighted whole. Umbraco indexes the content name as "Umb_Name"
    /// in <see cref="TextRelevance.TextsR1"/>. Empty for no title highlight.
    /// </summary>
    public string? TitleField { get; set; } = "Umb_Name";

    public TextRelevance TitleRelevance { get; set; } = TextRelevance.TextsR1;

    /// <summary>
    /// The Umbraco field (a property alias) a snippet is taken from. Text strings, text areas and the paragraphs of
    /// rich text are indexed in <see cref="TextRelevance.Texts"/>. Empty for no snippet.
    /// </summary>
    public string? SnippetField { get; set; } = "bodyText";

    public TextRelevance SnippetRelevance { get; set; } = TextRelevance.Texts;
}

/// <summary>
/// The relevance tiers of Umbraco Search texts (<c>IndexValue.Texts</c> to <c>IndexValue.TextsR3</c>).
/// </summary>
public enum TextRelevance
{
    Texts,
    TextsR1,
    TextsR2,
    TextsR3
}
