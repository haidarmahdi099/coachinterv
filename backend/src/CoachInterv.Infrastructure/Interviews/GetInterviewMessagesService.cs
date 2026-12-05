using CoachInterv.Application.Features.Sessions.GetInterviewMessages;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoachInterv.Infrastructure.Interviews;

public class GetInterviewMessagesService : IGetInterviewMessagesService
{
    private readonly CoachIntervDbContext _dbContext;

    public GetInterviewMessagesService(CoachIntervDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetInterviewMessagesResponse?> GetAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var sessionExists = await _dbContext.InterviewSessions
            .AnyAsync(
                x => x.Id == sessionId &&
                     x.InterviewPlan.CandidateProfile.UserId == userId,
                cancellationToken);

        if (!sessionExists)
        {
            return null;
        }

        var messages = await _dbContext.InterviewMessages
            .AsNoTracking()
            .Where(x => x.InterviewSessionId == sessionId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .Select(x => new InterviewMessageItemResponse
            {
                Id = x.Id,
                Role = x.Role.ToString(),
                Content = x.Content,

                Action = x.Action.HasValue
        ? x.Action.Value.ToString()
        : null,

                InterviewPlanTopicId = x.InterviewPlanTopicId,

                ReplyToMessageId = x.ReplyToMessageId,

                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return new GetInterviewMessagesResponse
        {
            InterviewSessionId = sessionId,
            Messages = messages
        };
    }
}