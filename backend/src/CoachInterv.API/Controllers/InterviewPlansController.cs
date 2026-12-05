using CoachInterv.Application.Interfaces.Interviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CoachInterv.API.Controllers;

[ApiController]
[Route("api/interview-plans")]
[Authorize]
public class InterviewPlansController : ControllerBase
{
    private readonly IGenerateInterviewPlanService _generateService;
    private readonly IGetInterviewPlanService _getService;
    private readonly IGetInterviewPlanHistoryService _getHistoryService;

    public InterviewPlansController(
        IGenerateInterviewPlanService generateService,
        IGetInterviewPlanService getService,
        IGetInterviewPlanHistoryService getHistoryService)
    {
        _generateService = generateService;
        _getService = getService;
        _getHistoryService = getHistoryService;
    }

    [HttpPost("generate")]
    public async Task<IActionResult> Generate(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var response = await _generateService.GenerateAsync(
                userId,
                cancellationToken);

            if (response is null)
            {
                return NotFound(new
                {
                    message = "Candidate profile not found."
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var response = await _getService.GetAsync(
            id,
            userId,
            cancellationToken);

        if (response is null)
        {
            return NotFound(new
            {
                message = "Interview plan not found."
            });
        }

        return Ok(response);
    }

    [HttpGet]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        if (page < 1)
        {
            return BadRequest(new
            {
                message = "Page must be greater than or equal to 1."
            });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "Page size must be between 1 and 100."
            });
        }

        var response = await _getHistoryService.GetAsync(
            userId,
            page,
            pageSize,
            cancellationToken);

        return Ok(response);
    }
}