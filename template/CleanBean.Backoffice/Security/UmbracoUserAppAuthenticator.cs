using System.Runtime.Serialization;
using Google.Authenticator;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;

namespace CleanBean.Backoffice.Security;

/// <summary>
/// The setup payload the backoffice's default 2FA UI renders: a QR code for
/// the authenticator app plus the shared secret for manual entry.
/// </summary>
[DataContract]
public class TwoFactorAuthInfo : ISetupTwoFactorModel
{
    [DataMember(Name = "qrCodeSetupImageUrl")]
    public string? QrCodeSetupImageUrl { get; set; }

    [DataMember(Name = "secret")]
    public string? Secret { get; set; }
}

/// <summary>
/// Authenticator-app (TOTP) two-factor provider for backoffice users, per
/// the official "Two-factor Authentication" docs (security review F7).
/// Registered by <see cref="Composing.TwoFactorAuthComposer"/>; the matching
/// mfaLoginProvider manifest in wwwroot/App_Plugins/TwoFactorProviders surfaces it in
/// the backoffice's built-in enable-2FA UI (user profile → Security). Works
/// with Google/Microsoft Authenticator and compatible TOTP apps. Enabling it
/// per account stays a user action in the backoffice — this only makes the
/// provider available.
/// </summary>
public class UmbracoUserAppAuthenticator : ITwoFactorProvider
{
    public const string Name = "UmbracoUserAppAuthenticator";

    private readonly IUserService _userService;

    public UmbracoUserAppAuthenticator(IUserService userService)
        => _userService = userService;

    public string ProviderName => Name;

    public async Task<ISetupTwoFactorModel> GetSetupDataAsync(Guid userOrMemberKey, string secret)
    {
        IUser? user = await _userService.GetAsync(userOrMemberKey);
        ArgumentNullException.ThrowIfNull(user);

        var twoFactorAuthenticator = new TwoFactorAuthenticator();
        SetupCode setupInfo = twoFactorAuthenticator.GenerateSetupCode(
            "Clean Bean backoffice", user.Username, secret, false);

        return new TwoFactorAuthInfo
        {
            QrCodeSetupImageUrl = setupInfo.QrCodeSetupImageUrl,
            Secret = secret,
        };
    }

    public bool ValidateTwoFactorPIN(string secret, string code)
        => new TwoFactorAuthenticator().ValidateTwoFactorPIN(secret, code);

    public bool ValidateTwoFactorSetup(string secret, string token)
        => ValidateTwoFactorPIN(secret, token);
}
