using Examine.Lucene;
using Examine.Lucene.Analyzers;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace CleanBean.Core.Composing;

/// <summary>
/// Makes the site search ignore accents, so "cafe" finds "café". The index the site
/// search reads (Examine's External index, which holds the pages and the menu item
/// nodes) gets Examine's culture invariant analyzer, which folds accents as it
/// indexes and as it searches. Umbraco's own default, the standard analyzer, does not.
/// </summary>
/// <remarks>
/// An existing index keeps its old text until it is rebuilt, from the Examine
/// Management dashboard in the backoffice's Settings section. A fresh install
/// builds it this way. PostConfigure, so this runs after Umbraco's own settings
/// for the index.
/// </remarks>
public class SearchIndexComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.Services.PostConfigure<LuceneDirectoryIndexOptions>(
            UmbracoConstants.UmbracoIndexes.ExternalIndexName,
            options => options.Analyzer = new CultureInvariantStandardAnalyzer());
}
