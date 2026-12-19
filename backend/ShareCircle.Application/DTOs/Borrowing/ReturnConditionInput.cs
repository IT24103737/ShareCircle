using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Borrowing;

public sealed class ReturnConditionInput
{
    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter<ItemCondition>))]
    public ItemCondition Condition { get; init; }

    [StringLength(500)]
    public string? Note { get; init; }
}
