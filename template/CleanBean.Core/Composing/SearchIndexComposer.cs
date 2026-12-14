using Examine.Lucene;
using Examine.Lucene.Analyzers;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace CleanBean.Core.Composing;

/// <summary>
/// Makes the site search ignore accents, so "cafe" finds "café". The two indexes the
/// site search reads (published pages and Library elements) use Examine's culture
/// invariant analyzer, which folds accents as it indexes and as it searches. Umbraco
/// Search's own default does not.
/// </summary>
/// <remarks>
/// An existing index keeps its old text until it is rebuilt, from the backoffice's
/// Settings section. A fresh install builds them this way.
/// </remarks>
public class SearchIndexComposer : IComposer
{
    private static readonly string[] FoldedIndexes =
    [
        UmbracoConstants.Search.IndexAliases.PublishedContent,
        UmbracoConstants.Search.IndexAliases.DraftElements,
    ];

    public void Compose(IUmbracoBuilder builder)
    {
        foreach (string index in FoldedIndexes)
        {
            builder.Services.PostConfigure<LuceneDirectoryIndexOptions>(index, options =>
                options.Analyzer = new CultureInvariantStandardAnalyzer());
        }
    }
}
