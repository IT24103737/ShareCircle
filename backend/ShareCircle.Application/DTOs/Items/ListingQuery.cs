using System.ComponentModel.DataAnnotations;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.DTOs.Items;

public class ListingPageQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

public sealed class ListingQuery : ListingPageQuery
{
    [StringLength(100)]
    public string? Search { get; init; }

    public Guid? CategoryId { get; init; }

    public Guid? OwnerId { get; init; }

    public ListingType? ListingType { get; init; }

    [StringLength(100)]
    public string? City { get; init; }

    public bool? IsAvailable { get; init; }
}
