namespace ShareCircle.Application.Templates;

public static class SmsTemplates
{
    public static string PhoneVerification(
        string code,
        int expirationMinutes)
    {
        return $"Your ShareCircle verification code is {code}. " +
               $"It expires in {expirationMinutes} minutes. " +
               "Do not share this code with anyone.";
    }
}