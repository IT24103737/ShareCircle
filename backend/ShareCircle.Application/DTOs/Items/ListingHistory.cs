using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Items;

public sealed record ListingHistory(ItemCondition CurrentCondition, IReadOnlyList<ListingHistoryEvent> Events);

public sealed record ListingHistoryEvent(string Type, DateTimeOffset OccurredAt,
    ItemCondition? Condition = null, string? Note = null);
