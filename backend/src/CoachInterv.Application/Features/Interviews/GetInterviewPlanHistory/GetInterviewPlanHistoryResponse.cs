namespace CoachInterv.Application.Features.Interviews.GetInterviewPlanHistory;

public class GetInterviewPlanHistoryResponse
{
    public List<GetInterviewPlanHistoryItemResponse> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage { get; set; }

    public bool HasNextPage { get; set; }
}