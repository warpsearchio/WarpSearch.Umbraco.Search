using System.Net;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Faceting;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Services;
using WarpSearch.Umbraco.Search.Highlighting;
using SearchConstants = Umbraco.Cms.Core.Constants.Search;

namespace WarpSearch.Umbraco.Search.Site;

/// <summary>
/// A small product search page over the published content index: free text with highlighting, a category facet
/// with multi-select counts and a price range facet. /search?q=...&amp;culture=en-US&amp;category=shoes
/// </summary>
public static class SearchPage
{
    private static readonly IntegerRangeFacetRange[] PriceRanges =
    [
        new("Under 50", null, 50),
        new("50 to 150", 50, 150),
        new("150 and up", 150, null)
    ];

    public static async Task<IResult> RenderAsync(HttpRequest request, ISearcherResolver searcherResolver, IContentService contentService)
    {
        string? query = request.Query["q"].FirstOrDefault();
        string culture = request.Query["culture"].FirstOrDefault() ?? "en-US";
        string[] categories = request.Query["category"].Where(value => string.IsNullOrWhiteSpace(value) is false).Select(value => value!).ToArray();

        ISearcher searcher = searcherResolver.GetRequiredSearcher(SearchConstants.IndexAliases.PublishedContent);
        SearchResult result = await searcher.SearchAsync(
            SearchConstants.IndexAliases.PublishedContent,
            query: string.IsNullOrWhiteSpace(query) ? null : query,
            filters: categories.Length > 0 ? [new KeywordFilter(DemoData.CategoryContentIndexer.FieldName, categories, false)] : null,
            facets: [new KeywordFacet(DemoData.CategoryContentIndexer.FieldName), new IntegerRangeFacet("price", PriceRanges)],
            culture: culture,
            take: 20);

        var html = new StringBuilder();
        html.Append($$"""
            <!DOCTYPE html>
            <html lang="{{Encode(culture)}}">
            <head>
            <meta charset="utf-8">
            <title>Search{{(string.IsNullOrWhiteSpace(query) ? "" : $": {Encode(query)}")}} | Outdoor shop</title>
            <style>
              body { font-family: system-ui, sans-serif; margin: 0; background: #f6f7fb; color: #1b264f; }
              header { background: #1b264f; color: #fff; padding: 18px 40px; display: flex; align-items: center; gap: 16px; }
              header h1 { font-size: 20px; margin: 0; font-weight: 600; }
              header span { opacity: .7; font-size: 13px; }
              main { display: grid; grid-template-columns: 240px 1fr; gap: 32px; padding: 28px 40px; max-width: 1100px; }
              form.search { grid-column: 1 / -1; display: flex; gap: 8px; }
              form.search input[type=text] { flex: 1; font-size: 17px; padding: 10px 14px; border: 1px solid #c8cbd9; border-radius: 6px; }
              form.search select, form.search button { font-size: 15px; padding: 8px 14px; border-radius: 6px; border: 1px solid #c8cbd9; background: #fff; }
              form.search button { background: #3544b1; color: #fff; border-color: #3544b1; }
              aside h2 { font-size: 13px; text-transform: uppercase; letter-spacing: .06em; color: #68708f; margin: 18px 0 8px; }
              aside a { display: flex; justify-content: space-between; padding: 5px 8px; border-radius: 5px; color: inherit; text-decoration: none; }
              aside a.on { background: #e3e6f7; font-weight: 600; }
              aside a span { color: #68708f; }
              .count { color: #68708f; margin: 0 0 14px; font-size: 14px; }
              article { background: #fff; border-radius: 8px; padding: 14px 18px; margin-bottom: 10px; box-shadow: 0 1px 2px rgba(0,0,0,.06); }
              article h3 { margin: 0 0 6px; font-size: 17px; }
              article p { margin: 0; color: #424a6b; }
              article .meta { margin-top: 8px; font-size: 13px; color: #68708f; }
              mark { background: #ffe58a; color: inherit; padding: 0 2px; border-radius: 2px; }
            </style>
            </head>
            <body>
            <header><h1>Outdoor shop</h1><span>Umbraco 19 &middot; search by WarpSearch</span></header>
            <main>
            <form class="search" method="get" action="/search">
              <input type="text" name="q" value="{{Encode(query)}}" placeholder="Search products" autofocus>
              <select name="culture">
                <option value="en-US"{{(culture == "en-US" ? " selected" : "")}}>English</option>
                <option value="da-DK"{{(culture == "da-DK" ? " selected" : "")}}>Dansk</option>
              </select>
              <button type="submit">Search</button>
            </form>
            <aside>
            """);

        FacetResult? categoryFacet = result.Facets.FirstOrDefault(facet => facet.FieldName == DemoData.CategoryContentIndexer.FieldName);
        html.Append("<h2>Category</h2>");
        foreach (KeywordFacetValue value in categoryFacet?.Values.OfType<KeywordFacetValue>() ?? [])
        {
            bool on = categories.Contains(value.Key);
            string[] next = on ? categories.Where(category => category != value.Key).ToArray() : [.. categories, value.Key];
            html.Append($"""<a class="{(on ? "on" : "")}" href="{Encode(Url(query, culture, next))}">{Encode(value.Key)} <span>{value.Count}</span></a>""");
        }

        FacetResult? priceFacet = result.Facets.FirstOrDefault(facet => facet.FieldName == "price");
        html.Append("<h2>Price</h2>");
        foreach (IntegerRangeFacetValue value in priceFacet?.Values.OfType<IntegerRangeFacetValue>() ?? [])
        {
            html.Append($"""<a>{Encode(value.Key)} <span>{value.Count}</span></a>""");
        }

        html.Append($"""</aside><section><p class="count">{result.Total} result{(result.Total == 1 ? "" : "s")}{(string.IsNullOrWhiteSpace(query) ? "" : $" for &ldquo;{Encode(query)}&rdquo;")}</p>""");
        foreach (Document document in result.Documents)
        {
            IContent? content = contentService.GetById(document.Id);
            string name = content?.GetCultureName(culture) ?? content?.Name ?? document.Id.ToString();
            html.Append("<article>");
            html.Append($"<h3>{document.HighlightedTitle(name)}</h3>");
            if (document.HighlightedSnippet() is { } snippet)
            {
                html.Append($"<p>{snippet}</p>");
            }
            else if (content?.GetValue<string>("description", culture) is { } description)
            {
                html.Append($"<p>{Encode(description)}</p>");
            }

            if (content?.GetValue<int?>("price") is { } price)
            {
                html.Append($"""<div class="meta">{Encode(content.GetValue<string>("category"))} &middot; ${price}</div>""");
            }

            html.Append("</article>");
        }

        html.Append("</section></main></body></html>");
        return Results.Content(html.ToString(), "text/html; charset=utf-8");
    }

    private static string Url(string? query, string culture, string[] categories)
    {
        var parameters = new List<KeyValuePair<string, string?>> { new("q", query), new("culture", culture) };
        parameters.AddRange(categories.Select(category => new KeyValuePair<string, string?>("category", category)));
        return QueryHelpers.AddQueryString("/search", parameters);
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
