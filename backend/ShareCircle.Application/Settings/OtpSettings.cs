namespace ShareCircle.Application.Settings;

public class OtpSettings
{
    public const string SectionName = "Otp";

    public int Length { get; set; } = 6;

    public int ExpirationMinutes { get; set; } = 5;

    public int MaxAttempts { get; set; } = 5;

    public int ResendCooldownSeconds { get; set; } = 60;

    public string SecretKey { get; set; } = string.Empty;
}