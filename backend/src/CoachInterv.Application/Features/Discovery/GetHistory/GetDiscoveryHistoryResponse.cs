namespace CoachInterv.Application.Features.Discovery.GetHistory;

public class GetDiscoveryHistoryResponse
{
    public List<GetDiscoveryHistoryItemResponse> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage { get; set; }

    public bool HasNextPage { get; set; }
}