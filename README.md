<img src="https://raw.githubusercontent.com/warpsearchio/WarpSearch.Umbraco.Search/main/docs/logo.png" alt="WarpSearch" width="300">

# WarpSearch for Umbraco Search

[![NuGet](https://img.shields.io/nuget/v/WarpSearch.Umbraco.Search)](https://www.nuget.org/packages/WarpSearch.Umbraco.Search)
[![Umbraco Marketplace](https://img.shields.io/badge/Umbraco-Marketplace-3544b1)](https://marketplace.umbraco.com/package/warpsearch.umbraco.search)
[![Build](https://github.com/warpsearchio/WarpSearch.Umbraco.Search/actions/workflows/build.yml/badge.svg)](https://github.com/warpsearchio/WarpSearch.Umbraco.Search/actions/workflows/build.yml)

[WarpSearch](https://warpsearch.io/) is a fast, affordable serverless search service. This package is a provider for
Umbraco Search, which is built into Umbraco 19 with Examine as its default, replaceable provider. The package
replaces Examine: it stores your Umbraco content, media, member and element indexes in WarpSearch and answers
searches from there, so you get fast full-text search, filters and facets without running a search cluster or
keeping Examine (Lucene) index files on your web servers.

![Settings > Search with the built-in indexes in WarpSearch](https://raw.githubusercontent.com/warpsearchio/WarpSearch.Umbraco.Search/main/docs/screenshots/backoffice-indexes.jpg)

### Why replace Examine

- **No index files on web servers.** Examine keeps a Lucene index on every server. With WarpSearch there is nothing
  to copy, warm up, or rebuild when a server starts, scales out or moves to a new instance.
- **One index for load-balanced sites.** Every server reads the same collection, so all servers return the same
  results right after a publish.
- **Facets and relevance out of the box.** Multi-select facets, relevance tiers and highlighting work through the
  standard Umbraco Search API, so your search code does not change.

### Features

- Full-text search with Umbraco's relevance tiers (`TextsR1` to `TextsR3`), prefix matching as you type
- Keyword, integer, decimal and date filters, exact and range
- Exact and range facets with multi-select counts (each facet ignores its own selection)
- Sorting by score, text, keyword, number and date, and paging
- Highlighting: the matched words in the title and a snippet of the body, with a safe HTML renderer
- Culture and segment variants, and protected content by member and member group
- The backoffice index overview, health, rebuild and test search work as with any provider
- All indexes live in one WarpSearch collection, so it runs on the free plan
- Rebuilds are sent in batches, so a rebuild costs a few requests per hundred items
- Load-balanced sites: every server reads the same collection, and only the server where a change happens writes it

## Requirements

- Umbraco 19 (.NET 11). Umbraco Search is part of Umbraco 19, so there is nothing else to install.
- For Umbraco 18 with Umbraco Search (`Umbraco.Cms.Search.Core` 18.2 or later), use version 18.x of this package.
- A [WarpSearch](https://warpsearch.io/) account. The free plan is enough to start.

## Set up WarpSearch

The package does not create collections, because that takes an admin key and the site only needs to write. Set up
WarpSearch once in the [console](https://warpsearch.io/console/):

1. Create a collection, for example `mysite_prod`. Leave the mapping empty: the package names its fields so
   WarpSearch types them automatically.
2. Create an API key with the **writer** role for the site.

Use one collection per site and environment. All of a site's search indexes share its collection.

## Installation

```bash
dotnet add package WarpSearch.Umbraco.Search
```

Register the provider in `Program.cs`, after `AddComposers()`, which adds Umbraco Search with Examine:

```csharp
using WarpSearch.Umbraco.Search.DependencyInjection;

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddDeliveryApi()
    .AddComposers()
    .AddWarpSearchProvider()
    .Build();
```

`AddWarpSearchProvider()` moves the five built-in indexes (`Umb_PublishedContent`, `Umb_Content`, `Umb_Media`,
`Umb_Members` and `Umb_Elements`) from Examine to WarpSearch.

Upgrading from Umbraco 18: remove `AddSearchCore()` and `AddBackOfficeSearch()` (Umbraco 19 adds them), and the
`Umbraco.Cms.Search.Core` and `Umbraco.Cms.Search.BackOffice` package references. The search types moved to
`Umbraco.Cms.Core.Search` and the index aliases and field names to `Umbraco.Cms.Core.Constants.Search`.

Add the collection and API key to `appsettings.json`. Keep it out of source control, for example in user secrets or an environment
variable (`WarpSearch__ApiKey`):

```json
{
  "WarpSearch": {
    "ApiKey": "ws_live_...",
    "Collection": "mysite_prod"
  }
}
```

Start the site and rebuild the indexes from **Settings > Search** in the backoffice. On startup the provider checks
the collection and logs what to do if it is missing or the key cannot write to it. From then on, content is indexed
as editors save and publish it, and is searchable within a second.

![Rebuilding an index from Settings > Search](https://raw.githubusercontent.com/warpsearchio/WarpSearch.Umbraco.Search/main/docs/screenshots/06-backoffice-rebuild-running.png)

## Searching

Search with Umbraco Search's `ISearcherResolver`, as with any provider:

```csharp
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying;
using Umbraco.Cms.Core.Search.Querying.Faceting;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Core.Search.Querying.Sorting;
using SearchConstants = Umbraco.Cms.Core.Constants.Search;

ISearcher searcher = searcherResolver.GetRequiredSearcher(SearchConstants.IndexAliases.PublishedContent);
SearchResult result = await searcher.SearchAsync(
    SearchConstants.IndexAliases.PublishedContent,
    query: "running shoes",
    filters: [new KeywordFilter("brand", ["acme"], false)],
    facets: [new KeywordFacet("brand"), new DecimalRangeFacet("price", [new("cheap", null, 50m), new("premium", 50m, null)])],
    sorters: [new ScoreSorter(Direction.Descending)],
    culture: "en-US",
    skip: 0,
    take: 10);
```

See the [Umbraco Search documentation](https://docs.umbraco.com/umbraco-cms/19.latest/develop-with-umbraco/search) for filters, facets, sorting and
protected content.

![A product search with multi-select category facets and price ranges, from the demo site in this repository](https://raw.githubusercontent.com/warpsearchio/WarpSearch.Umbraco.Search/main/docs/screenshots/02-shop-search-multiselect-facets.png)

### Highlighting

A search with free text marks the matched words in each result: the whole title, and one snippet of about 24 words
from a body field. Browse searches (filters and facets only) are not highlighted. By default the title is the content
name (`Umb_Name`) and the snippet comes from a `bodyText` property; set `Searcher:Highlight` to your own fields (see
[Configuration](#configuration)). Highlighting is part of the same search request.

![Search results with the matched words highlighted in the title and snippet](https://raw.githubusercontent.com/warpsearchio/WarpSearch.Umbraco.Search/main/docs/screenshots/01-shop-search-highlighting.png)

Umbraco Search's `Document` has no place for highlights, so the package adds extension members to it
(`using WarpSearch.Umbraco.Search.Highlighting;`):

```cshtml
@using WarpSearch.Umbraco.Search.Highlighting
@foreach (Document document in result.Documents)
{
    IPublishedContent? content = publishedContentCache.GetById(document.Id);
    <h3><a href="@content?.Url()">@document.HighlightedTitle(content?.Name)</a></h3>
    @if (document.HighlightedSnippet() is { } snippet)
    {
        <p>@snippet</p>
    }
}
```

- `HighlightedTitle(title)` returns the highlighted title, or the plain title you pass, encoded, when the title did
  not match. `HighlightedSnippet()` returns `null` when the body did not match: show no snippet then rather than the
  full text. A snippet may start or end mid-sentence.
- Both return `HtmlString`, which Razor writes as is. Matches are wrapped in `<mark>` elements; style them with CSS.
- `document.Highlight` gives the raw fragments (`Title`, `Snippet`, and `Fields` by WarpSearch field name).
  **Fragments are raw, untrusted text with `<mark>` tags added, not HTML.** Never write one with `@Html.Raw` or
  into `innerHTML`: content containing `<script>` would run. Render every fragment with
  `WarpSearchHighlighter.ToHtml(fragment)`, which HTML-encodes all text and creates the `<mark>` elements itself.
- Use the plain value from the content (not a fragment) for anything that is not HTML, such as a `title`
  attribute, the search box or analytics.
- Highlighted results are `Document` records of a derived type, so they do not compare equal to a
  `new Document(id, objectType)`. Compare documents by `Id`.
- A search in a segment highlights the default (non-segment) values of the title and snippet fields.

## Configuration

All settings live under `WarpSearch`:

| Setting | Default | Description |
|---|---|---|
| `ApiKey` | | Your WarpSearch API key, with the writer role on the collection. Required. |
| `Collection` | `umbraco` | The WarpSearch collection for this site's indexes. Create it in the console first. |
| `TextAnalysis` | `Standard` | `Standard` folds case and works for every language. `English` adds accent folding and English stemming (`ponies` finds `pony`). Rebuild the indexes after changing it. |
| `RequestTimeout` | `00:00:30` | Timeout of a single request. Rate-limited, warming-up and failed requests are retried with backoff, honoring `Retry-After`. |
| `Indexer:BatchSize` | `100` | Documents per write request during a rebuild. Keep it within your plan's documents per request. |
| `Indexer:DeleteLookupPageSize` | `50` | Page size when finding documents to delete. Keep it within your plan's hits per search. |
| `Indexer:RebuildIdleFlush` | `00:00:10` | A rebuild that writes nothing for this long is treated as finished. |
| `Searcher:MaxFacetValues` | `100` | Values returned per exact facet. Keep it within your plan's facet size. |
| `Searcher:BoostFactorTextR1` to `R3` | `6`, `4`, `2` | Weight of each relevance tier in free-text search. |
| `Searcher:Highlight:Enabled` | `true` | Highlight free-text searches. |
| `Searcher:Highlight:TitleField` | `Umb_Name` | The Umbraco field highlighted whole as the title. Empty for none. |
| `Searcher:Highlight:TitleRelevance` | `TextsR1` | The relevance tier the title text is indexed in (`Texts`, `TextsR1`, `TextsR2` or `TextsR3`). |
| `Searcher:Highlight:SnippetField` | `bodyText` | The Umbraco field (property alias) a snippet is taken from. Empty for none. |
| `Searcher:Highlight:SnippetRelevance` | `Texts` | The relevance tier of the snippet text. Text strings, text areas and rich text paragraphs are `Texts`; rich text headings are `TextsR1` to `R3`. |

The package always talks to `https://api.warpsearch.io`.

### Using WarpSearch for some indexes only

`AddWarpSearchProvider()` moves all five built-in indexes to WarpSearch. To keep some on Examine, register
WarpSearch yourself, after `AddComposers()`, and choose the indexes:

```csharp
builder.Services.AddWarpSearch(builder.Config);
builder.AddWarpSearchNotificationHandlers();
builder.Services.Configure<IndexOptions>(options =>
    options.RegisterWarpSearchContentIndex<IPublishedContentChangeStrategy>(
        Umbraco.Cms.Core.Constants.Search.IndexAliases.PublishedContent,
        UmbracoObjectTypes.Document));
```

Custom indexes are registered the same way.

## Good to know

- **Plan limits.** Your plan sets the hits per search, paging depth, facets per search and requests per second.
  A search beyond them is logged and returns no results, so keep page sizes and facet counts within your plan.
  `GET https://api.warpsearch.io/v1/usage` shows your limits.
- **Documents.** Each culture of a content item is one WarpSearch document, so the document count in the backoffice
  counts cultures.
- **Rebuilds.** A rebuild deletes the index's documents and writes them again, so results are incomplete until it
  finishes. Documents written during a rebuild become searchable when it completes.
- **Startup.** Examine rebuilds indexes that have no local Lucene index two minutes after startup. Indexes in
  WarpSearch are left out of that job, so restarting or adding a server never rebuilds them.
- **Field names.** WarpSearch field names allow letters, digits and single underscores, so other characters in
  Umbraco field names are replaced. `my-field` and `my_field` therefore share a WarpSearch field.
- **Suggestions** are not supported yet. `maxSuggestions` is ignored.

## Development

You need the .NET 11 SDK. The solution has the package, its tests and a demo site:

| Project | |
|---|---|
| `src/WarpSearch.Umbraco.Search` | The package. |
| `tests/WarpSearch.Umbraco.Search.Tests` | Integration tests against a real WarpSearch, plus a few that need nothing. |
| `src/WarpSearch.Umbraco.Search.Site` | An Umbraco 19 site that seeds a small English and Danish product catalog on first start and serves a search page with highlighting and facets at `/search?q=...&culture=en-US`, and JSON at `/api/search`. |

```bash
dotnet build
WARPSEARCH_API_KEY=ws_live_... WARPSEARCH_COLLECTION=umbracotest dotnet test
```

The integration tests write to the collection in `WARPSEARCH_COLLECTION` (default `umbracotest`), which you create
in the console and give the key the writer role on. Each run uses its own `test_...` indexes in it and deletes their
documents afterwards. Without `WARPSEARCH_API_KEY` the integration tests are **skipped**, not failed, so check the
summary for skipped tests.

To run the demo site, copy `src/WarpSearch.Umbraco.Search.Site/appsettings.Local.json.example` to
`appsettings.Local.json`, add your API key and collection, and `dotnet run` in that folder. The backoffice login is
`admin@example.com` / `Admin1234567!`. The demo site is for local use only: in Development it serves unauthenticated
demo endpoints (`/api/demo/edit`, `/api/demo/rebuild`) that answer only on localhost.

To release, push a version tag such as `19.0.1` or `v19.0.1` (`19.1.0-beta.1` for a prerelease). `main` is the
Umbraco 19 line; fixes for Umbraco 18 go on the `release/18` branch and are released from there with an `18.x` tag. The release
workflow tests the package, publishes it to NuGet with that version and creates a GitHub release; the Umbraco
Marketplace picks it up from NuGet.

Restore reports vulnerability advisories (NU1902, NU1903) for packages that Umbraco depends on. They are reported as
warnings and do not fail the build.

## Transport security and post-quantum readiness

Use HTTPS with certificate and hostname verification enabled. Never disable verification to work around an old runtime or a private CA: install the trusted CA instead. API credentials and indexed documents must not cross plaintext connections.

HttpClient delegates TLS to the operating system. On Linux, hybrid ML-KEM availability depends on the distribution’s OpenSSL and .NET integration; Windows and macOS depend on their native TLS providers. A .NET version alone does not establish PQ support.

Hybrid post-quantum TLS combines classical key exchange with ML-KEM. It protects the connection only when both endpoints negotiate a hybrid group (for example, `X25519MLKEM768`); TLS 1.3 or an AES cipher name alone is not evidence of that. Keep the runtime and trust store patched, and verify the negotiated group on the actual production connection. Public endpoints retain compatibility with classical TLS clients during migration, so a successful request alone does not prove PQ protection.

This change does not replace certificate signatures, webhook HMACs or API tokens with post-quantum signatures. Do not add application-level encryption or custom cryptography to the connector.

## License

MIT, see [LICENSE](https://github.com/warpsearchio/WarpSearch.Umbraco.Search/blob/main/LICENSE). The document
layout and query translation follow Kenn Jacobsen's
[Elasticsearch provider for Umbraco Search](https://github.com/kjac/Kjac.SearchProvider.Elasticsearch); see
[NOTICE](https://github.com/warpsearchio/WarpSearch.Umbraco.Search/blob/main/NOTICE).
