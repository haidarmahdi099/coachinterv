using CoachInterv.Application.Features.Sessions.AddAssistantInterviewMessage;
using CoachInterv.Application.Features.Sessions.AddInterviewMessage;
using CoachInterv.Application.Features.Sessions.CreateInterviewSession;
using CoachInterv.Application.Features.Voice.PersistInterviewVoiceMessage;
using CoachInterv.Application.Features.Voice.GetInterviewVoiceContext;
using CoachInterv.Application.Interfaces.Sessions;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Infrastructure.AgentCommunication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CoachInterv.API.Controllers;

[ApiController]
[Route("api/interview-sessions")]
[Authorize]
public class InterviewSessionsController : ControllerBase
{
    private readonly ICreateInterviewSessionService _createService;
    private readonly IStartInterviewSessionService _startService;
    private readonly IGetInterviewSessionService _getService;
    private readonly ICompleteInterviewSessionService _completeService;
    private readonly ICancelInterviewSessionService _cancelService;
    private readonly IGetInterviewMessagesService _getMessagesService;
    private readonly ISendInterviewMessageService _sendMessageService;
    private readonly IAddAssistantInterviewMessageService _addAssistantMessageService;
    private readonly IGetInterviewSessionHistoryService _getHistoryService;
    private readonly IStartVoiceInterviewSessionService _startVoiceService;
    private readonly IGenerateVoiceTokenService _generateVoiceTokenService;
    private readonly IPersistInterviewVoiceMessageService _persistVoiceMessageService;
    private readonly IGetInterviewVoiceContextService _getVoiceContextService;
    private readonly ICompleteInterviewVoiceSessionService _completeVoiceSessionService;

    public InterviewSessionsController(
        ICreateInterviewSessionService createService,
        IStartInterviewSessionService startService,
        IGetInterviewSessionService getService,
        ICompleteInterviewSessionService completeService,
        ICancelInterviewSessionService cancelService,
        IGetInterviewMessagesService getMessagesService,
        ISendInterviewMessageService sendMessageService,
        IAddAssistantInterviewMessageService addAssistantMessageService,
        IGetInterviewSessionHistoryService getHistoryService,
        IStartVoiceInterviewSessionService startVoiceService,
        IGenerateVoiceTokenService generateVoiceTokenService,
        IPersistInterviewVoiceMessageService persistVoiceMessageService,
        IGetInterviewVoiceContextService getVoiceContextService,
        ICompleteInterviewVoiceSessionService completeVoiceSessionService)
    {
        _createService = createService;
        _startService = startService;
        _getService = getService;
        _completeService = completeService;
        _cancelService = cancelService;
        _getMessagesService = getMessagesService;
        _sendMessageService = sendMessageService;
        _addAssistantMessageService = addAssistantMessageService;
        _getHistoryService = getHistoryService;
        _startVoiceService = startVoiceService;
        _generateVoiceTokenService = generateVoiceTokenService;
        _persistVoiceMessageService = persistVoiceMessageService;
        _getVoiceContextService = getVoiceContextService;
        _completeVoiceSessionService = completeVoiceSessionService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateInterviewSessionRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        if (request.InterviewPlanId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "A valid interview plan ID is required."
            });
        }

        var response = await _createService.CreateAsync(
            request.InterviewPlanId,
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var response = await _getService.GetAsync(
            id,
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

    [HttpPost("{id:guid}/start")]
    public async Task<IActionResult> Start(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _startService.StartAsync(
                id,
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
                    message = "The Interview Agent is currently unavailable."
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

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _completeService.CompleteAsync(
                id,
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
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _cancelService.CancelAsync(
                id,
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
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var response = await _getMessagesService.GetAsync(
            id,
            userId,
            cancellationToken);

        if (response is null)
            return NotFound();

        return Ok(response);
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> AddMessage(
    Guid id,
    [FromBody] AddInterviewMessageRequest request,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var errors = AddInterviewMessageRequestValidator.Validate(request);

        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            var response = await _sendMessageService.SendAsync(
                id,
                userId,
                request.Content,
                cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    message = "The Interview Agent is currently unavailable."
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

    [Authorize(
        AuthenticationSchemes =
            AgentApiKeyAuthenticationHandler.SchemeName)]
    [HttpPost("{id:guid}/assistant-messages")]
    public async Task<IActionResult> AddAssistantMessage(
        Guid id,
        [FromBody] AddAssistantInterviewMessageRequest request,
        CancellationToken cancellationToken)
    {
        var errors =
            AddAssistantInterviewMessageRequestValidator.Validate(request);

        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            var response = await _addAssistantMessageService.AddAsync(
                id,
                request,
                cancellationToken);

            if (response is null)
                return NotFound();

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

    [HttpGet]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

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

    [HttpPost("{id:guid}/voice/start")]
    public async Task<IActionResult> StartVoice(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _startVoiceService.StartAsync(
                id,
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
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }

    [HttpPost("{id:guid}/voice/token")]
    public async Task<IActionResult> GenerateVoiceToken(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _generateVoiceTokenService.GenerateAsync(
                id,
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
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }

    [Authorize(AuthenticationSchemes = VoiceWorkerApiKeyAuthenticationHandler.SchemeName)]
    [HttpGet("{id:guid}/voice/context")]
    public async Task<IActionResult> GetVoiceContext(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _getVoiceContextService.GetAsync(id, cancellationToken);
            return response is null ? NotFound() : Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [Authorize(AuthenticationSchemes = VoiceWorkerApiKeyAuthenticationHandler.SchemeName)]
    [HttpPost("{id:guid}/voice/complete")]
    public async Task<IActionResult> CompleteVoice(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _completeVoiceSessionService.CompleteAsync(
                id,
                cancellationToken);
            return response is null ? NotFound() : Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [Authorize(AuthenticationSchemes = VoiceWorkerApiKeyAuthenticationHandler.SchemeName)]
    [HttpPost("{id:guid}/voice/messages")]
    public async Task<IActionResult> PersistVoiceMessage(
    Guid id,
    [FromBody] PersistInterviewVoiceMessageRequest request,
    CancellationToken cancellationToken)
    {
        var errors =
            PersistInterviewVoiceMessageRequestValidator.Validate(request);

        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            var response = await _persistVoiceMessageService.PersistAsync(
                id,
                request,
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
        catch (InvalidOperationException exception)
        {
            return Conflict(new
            {
                message = exception.Message
            });
        }
    }
}
