using ShareCircle.Application.Templates;
using Xunit;

namespace ShareCircle.UnitTests.Templates;

public class SmsTemplatesTests
{
    [Fact]
    public void PhoneVerification_ContainsOtpCode()
    {
        var message = SmsTemplates.PhoneVerification("123456", 5);

        Assert.Contains("123456", message);
    }

    [Fact]
    public void PhoneVerification_ContainsExpiration()
    {
        var message = SmsTemplates.PhoneVerification("123456", 5);

        Assert.Contains("5 minutes", message);
    }

    [Fact]
    public void PhoneVerification_ContainsBrandName()
    {
        var message = SmsTemplates.PhoneVerification("123456", 5);

        Assert.Contains("ShareCircle", message);
    }

    [Fact]
    public void PhoneVerification_ContainsSecurityWarning()
    {
        var message = SmsTemplates.PhoneVerification("123456", 5);

        Assert.Contains("Do not share", message);
    }

    [Fact]
    public void PhoneVerification_PreservesLeadingZeros()
    {
        var message = SmsTemplates.PhoneVerification("001234", 5);

        Assert.Contains("001234", message);
    }
}
