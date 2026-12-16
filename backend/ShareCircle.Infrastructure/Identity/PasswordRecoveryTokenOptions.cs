using Microsoft.AspNetCore.Identity;

namespace ShareCircle.Infrastructure.Identity;

public sealed class PasswordRecoveryTokenOptions : DataProtectionTokenProviderOptions
{
    public const string ProviderName = "ShareCirclePasswordRecovery";

    public PasswordRecoveryTokenOptions()
    {
        Name = ProviderName;
        TokenLifespan = TimeSpan.FromMinutes(15);
    }
}
