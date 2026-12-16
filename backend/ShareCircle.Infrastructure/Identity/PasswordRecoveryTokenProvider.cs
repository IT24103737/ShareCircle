using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ShareCircle.Infrastructure.Identity;

internal sealed class PasswordRecoveryTokenProvider(
    IDataProtectionProvider dataProtection,
    IOptions<PasswordRecoveryTokenOptions> options,
    ILogger<DataProtectorTokenProvider<ApplicationUser>> logger)
    : DataProtectorTokenProvider<ApplicationUser>(dataProtection, options, logger)
{
}
