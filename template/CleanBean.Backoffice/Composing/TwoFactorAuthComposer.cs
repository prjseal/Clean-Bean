using CleanBean.Backoffice.Security;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Security;

namespace CleanBean.Backoffice.Composing;

/// <summary>
/// Registers the authenticator-app 2FA provider for backoffice users.
/// See <see cref="UmbracoUserAppAuthenticator"/>.
/// </summary>
public class TwoFactorAuthComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        var identityBuilder = new BackOfficeIdentityBuilder(builder.Services);
        identityBuilder.AddTwoFactorProvider<UmbracoUserAppAuthenticator>(UmbracoUserAppAuthenticator.Name);
    }
}
