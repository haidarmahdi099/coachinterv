
using CoachInterv.Application.Interfaces.Evaluation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CoachInterv.API.Controllers;

[ApiController]
[Route("api/interview-evaluations")]
[Authorize]
public class InterviewEvaluationsController : ControllerBase
{
    private readonly IGenerateInterviewEvaluationService _evaluationService;

    public InterviewEvaluationsController(
        IGenerateInterviewEvaluationService evaluationService)
    {
        _evaluationService = evaluationService;
    }

    [HttpPost("{sessionId:guid}/generate")]
    public async Task<IActionResult> Generate(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _evaluationService.GenerateAsync(
                sessionId,
                userId,
                cancellationToken);

            if (response is null)
            {
                return NotFound(new
                {
                    message = "Interview session not found."
                });
            }

            return Ok(response);
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    message = "The Interview Evaluation Agent is currently unavailable."
                });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }

    [HttpGet("{sessionId:guid}")]
    public async Task<IActionResult> Get(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _evaluationService.GetAsync(
                sessionId,
                userId,
                cancellationToken);

            if (response is null)
            {
                return NotFound(new
                {
                    message = "Interview evaluation not found."
                });
            }

            return Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }
}
