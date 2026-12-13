using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Configuration.Models;
using UmbracoConstants = Umbraco.Cms.Core.Constants;

namespace CleanBean.Membership.Composing;

/// <summary>
/// The member settings the forms are written for. A package cannot put them in
/// the host site's appsettings.json, so they are defaults set in code. Each one
/// gives way to a value the site sets itself in appsettings.json.
/// </summary>
public class MembershipSettingsComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // The register and reset forms ask for 8 characters with a letter and a
        // digit (the letter is checked by the form models). Umbraco's own
        // default is 10 characters, which would reject what the forms accept.
        if (builder.Config.GetSection(UmbracoConstants.Configuration.ConfigMemberPassword).Exists() is false)
        {
            builder.Services.Configure<MemberPasswordConfigurationSettings>(settings =>
            {
                settings.RequiredLength = 8;
                settings.RequireDigit = true;
            });
        }

        // Ten minutes, the wait the log in form's lockout message describes.
        // Umbraco's default locks a member out for 30 days.
        if (builder.Config.GetSection($"{UmbracoConstants.Configuration.ConfigSecurity}:{nameof(SecuritySettings.MemberDefaultLockoutTimeInMinutes)}").Exists() is false)
        {
            builder.Services.Configure<SecuritySettings>(settings => settings.MemberDefaultLockoutTimeInMinutes = 10);
        }
    }
}
