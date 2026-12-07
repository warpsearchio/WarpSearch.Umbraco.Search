using System.Reflection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Configuration;
using Umbraco.Cms.Core.Search.Indexing;
using WarpSearch.Umbraco.Search.Services;

namespace WarpSearch.Umbraco.Search.Extensions;

public static class IndexOptionsExtensions
{
    /// <summary>
    /// Registers a content index stored in WarpSearch. Only the server where a change happens writes it to
    /// WarpSearch, since all servers share the same collection.
    /// </summary>
    public static IndexOptions RegisterWarpSearchContentIndex<TContentChangeStrategy>(
        this IndexOptions indexOptions,
        string indexAlias,
        params UmbracoObjectTypes[] containedObjectTypes)
        where TContentChangeStrategy : class, IContentChangeStrategy
    {
        indexOptions.RegisterContentIndex<IWarpSearchIndexer, IWarpSearchSearcher, TContentChangeStrategy>(
            indexAlias,
            sameOriginOnly: true,
            containedObjectTypes);
        return indexOptions;
    }

    /// <summary>
    /// A copy of the content index registrations, without the indexes stored in WarpSearch.
    /// </summary>
    internal static IndexOptions WithoutWarpSearchIndexes(this IndexOptions indexOptions)
    {
        MethodInfo registerContentIndex = typeof(IndexOptions).GetMethods()
            .Single(method => method.Name == nameof(IndexOptions.RegisterContentIndex) && method.GetParameters().Length == 3);

        var copy = new IndexOptions();
        foreach (ContentIndexRegistration registration in indexOptions.GetContentIndexRegistrations())
        {
            if (typeof(IWarpSearchIndexer).IsAssignableFrom(registration.Indexer))
            {
                continue;
            }

            registerContentIndex
                .MakeGenericMethod(registration.Indexer, registration.Searcher, registration.ContentChangeStrategy)
                .Invoke(copy, [registration.IndexAlias, registration.SameOriginOnly, registration.ContainedObjectTypes.ToArray()]);
        }

        return copy;
    }
}
