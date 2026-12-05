using CoachInterv.Domain.Enums;

namespace CoachInterv.Application.Features.Interviews.GetInterviewPlanHistory;

public class GetInterviewPlanHistoryItemResponse
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string TargetRole { get; set; } = string.Empty;

    public ExperienceLevel ExperienceLevel { get; set; }

    public int EstimatedDurationMinutes { get; set; }

    public int TopicCount { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}