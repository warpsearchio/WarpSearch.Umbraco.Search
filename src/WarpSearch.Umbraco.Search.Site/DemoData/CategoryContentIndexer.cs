using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;

namespace WarpSearch.Umbraco.Search.Site.DemoData;

/// <summary>
/// Indexes a product's category as a keyword too, so the search page can filter and facet on it. A text box value is
/// indexed as text only.
/// </summary>
public sealed class CategoryContentIndexer : IContentIndexer
{
    public const string FieldName = "categoryKey";

    public Task<IEnumerable<IndexField>> GetIndexFieldsAsync(IContentBase content, string?[] cultures, bool published, CancellationToken cancellationToken)
    {
        var category = content.GetValue<string>("category", published: published);
        IEnumerable<IndexField> fields = string.IsNullOrWhiteSpace(category)
            ? []
            : [new IndexField(FieldName, new IndexValue { Keywords = [category.Trim().ToLowerInvariant()] }, null, null)];
        return Task.FromResult(fields);
    }
}

public sealed class CategoryContentIndexerComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.Services.AddTransient<IContentIndexer, CategoryContentIndexer>();
}
