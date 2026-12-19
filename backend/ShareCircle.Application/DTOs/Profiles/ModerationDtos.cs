using System.ComponentModel.DataAnnotations;

namespace ShareCircle.Application.DTOs.Profiles;

public sealed class ModerationRequest
{
    public bool Restricted { get; init; }
    [Required, StringLength(500, MinimumLength = 3)]
    public string Reason { get; init; } = string.Empty;
}
public sealed record ModerationMember(Guid Id, string DisplayName, bool IsActive, bool IsAdmin);
public sealed record ModerationListing(Guid Id, string Title, bool IsModerated, string Status);
public sealed record ModerationCommunityRequest(Guid Id, string Title, bool IsModerated, bool IsClosed);
public sealed record ModerationPage<T>(IReadOnlyList<T> Items, int Page, int TotalCount);
public enum ModerationStatus { Saved, NotFound, Protected, Conflict }
