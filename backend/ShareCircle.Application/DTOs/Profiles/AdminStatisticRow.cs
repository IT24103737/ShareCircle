namespace ShareCircle.Application.DTOs.Profiles;

public sealed record AdminStatisticRow(Guid Id, string Title, string Detail);
public sealed record AdminStatisticPage(IReadOnlyList<AdminStatisticRow> Items, int Page, int TotalCount);
