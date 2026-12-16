using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Items;

public sealed class ListingRequest
{
    public Guid CategoryId { get; init; }

    [Required]
    [StringLength(120)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; init; } = string.Empty;

    [EnumDataType(typeof(ItemCondition))]
    [JsonConverter(typeof(JsonStringEnumConverter<ItemCondition>))]
    public ItemCondition Condition { get; init; }

    [EnumDataType(typeof(ListingType))]
    [JsonConverter(typeof(JsonStringEnumConverter<ListingType>))]
    public ListingType ListingType { get; init; }

    [Required]
    [StringLength(100)]
    public string City { get; init; } = string.Empty;

    public bool IsAvailable { get; init; } = true;
}
