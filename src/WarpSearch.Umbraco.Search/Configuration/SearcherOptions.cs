namespace WarpSearch.Umbraco.Search.Configuration;

public sealed class SearcherOptions
{
    public int MaxFacetValues { get; set; } = 100;

    public float BoostFactorTextR1 { get; set; } = 6.0f;

    public float BoostFactorTextR2 { get; set; } = 4.0f;

    public float BoostFactorTextR3 { get; set; } = 2.0f;

    /// <summary>
    /// Which fields free-text searches highlight.
    /// </summary>
    public HighlightOptions Highlight { get; set; } = new();
}
