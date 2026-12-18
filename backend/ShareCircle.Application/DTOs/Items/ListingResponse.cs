using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Items;

public sealed record ListingResponse(
    Guid Id,
    Guid OwnerId,
    Guid CategoryId,
    string CategoryName,
    string Title,
    string Description,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ItemCondition>))] ItemCondition Condition,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ListingType>))] ListingType ListingType,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ListingStatus>))] ListingStatus Status,
    string City,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool HasPhoto)
{
    public bool CanRestore { get; init; } = true;
    public bool IsModerated { get; init; }
    public bool IsOnLoan { get; init; }
}

public sealed record ListingPage(
    IReadOnlyList<ListingResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
