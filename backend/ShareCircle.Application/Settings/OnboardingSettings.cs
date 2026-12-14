namespace ShareCircle.Application.Settings;

public class OnboardingSettings
{
    public const string SectionName = "Onboarding";

    public int ExpirationMinutes { get; set; } = 30;
}
