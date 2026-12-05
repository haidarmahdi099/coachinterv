
using CoachInterv.Application.Features.Discovery.AddAssistantMessage;
using CoachInterv.Application.Features.Discovery.AddMessage;
using CoachInterv.Application.Features.Voice.PersistDiscoveryVoiceMessage;
using CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;
using CoachInterv.Application.Interfaces.Discovery;
using CoachInterv.Application.Interfaces.Voice;
using CoachInterv.Infrastructure.AgentCommunication;
using CoachInterv.Infrastructure.Discovery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CoachInterv.API.Controllers;

[ApiController]
[Route("api/discovery/sessions")]
[Authorize]
public class DiscoverySessionsController : ControllerBase
{
    private readonly ICreateDiscoverySessionService _createSessionService;
    private readonly IGetDiscoverySessionService _getSessionService;
    private readonly IStartDiscoverySessionService _startSessionService;
    private readonly ICompleteDiscoverySessionService _completeSessionService;
    private readonly ICancelDiscoverySessionService _cancelSessionService;
    private readonly IGetDiscoveryHistoryService _getHistoryService;
    private readonly IGetDiscoveryMessagesService _getMessagesService;
    private readonly IAddAssistantDiscoveryMessageService _addAssistantMessageService;
    private readonly ISendDiscoveryMessageService _sendMessageService;
    private readonly IStartVoiceDiscoverySessionService _startVoiceSessionService;
    private readonly IGenerateVoiceDiscoveryTokenService _generateVoiceTokenService;
    private readonly IPersistDiscoveryVoiceMessageService _persistVoiceMessageService;
    private readonly IUpdateDiscoveryVoiceProgressService _updateVoiceProgressService;
    public DiscoverySessionsController(
        ICreateDiscoverySessionService createSessionService,
        IGetDiscoverySessionService getSessionService,
        IStartDiscoverySessionService startSessionService,
        ICompleteDiscoverySessionService completeSessionService,
        ICancelDiscoverySessionService cancelSessionService,
        IGetDiscoveryHistoryService getHistoryService,
        IGetDiscoveryMessagesService getMessagesService,
        IAddAssistantDiscoveryMessageService addAssistantMessageService,
        ISendDiscoveryMessageService sendMessageService,
        IStartVoiceDiscoverySessionService startVoiceSessionService,
        IGenerateVoiceDiscoveryTokenService generateVoiceTokenService,
        IPersistDiscoveryVoiceMessageService persistVoiceMessageService,
        IUpdateDiscoveryVoiceProgressService updateVoiceProgressService)
    {
        _createSessionService = createSessionService;
        _getSessionService = getSessionService;
        _startSessionService = startSessionService;
        _completeSessionService = completeSessionService;
        _cancelSessionService = cancelSessionService;
        _getHistoryService = getHistoryService;
        _getMessagesService = getMessagesService;
        _addAssistantMessageService = addAssistantMessageService;
        _sendMessageService = sendMessageService;
        _startVoiceSessionService = startVoiceSessionService;
        _generateVoiceTokenService = generateVoiceTokenService;
        _persistVoiceMessageService = persistVoiceMessageService;
        _updateVoiceProgressService = updateVoiceProgressService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSession(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var response = await _createSessionService.CreateAsync(
            userId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetSession),
            new { id = response.Id },
            response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetSession(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var response = await _getSessionService.GetAsync(
            id,
            userId,
            cancellationToken);

        if (response is null)
        {
            return NotFound(new
            {
                message = "Discovery session not found."
            });
        }

        return Ok(response);
    }

    [HttpPost("{id:guid}/start")]
    public async Task<IActionResult> StartSession(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var response = await _startSessionService.StartAsync(
                id,
                userId,
                cancellationToken);

            if (response is null)
            {
                return NotFound(new
                {
                    message = "Discovery session not found."
                });
            }

            return Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> CompleteSession(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _completeSessionService.CompleteAsync(
                id,
                userId,
                cancellationToken);

            if (response is null)
                return NotFound(new { message = "Discovery session not found." });

            return Ok(response);
        }
        catch (DiscoveryProfileIncompleteException exception)
        {
            return Conflict(new
            {
                message = exception.Message,
                missingFields = exception.MissingFields
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    message = "The Discovery Agent is currently unavailable."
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

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelSession(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _cancelSessionService.CancelAsync(
                id,
                userId,
                cancellationToken);

            if (response is null)
                return NotFound(new { message = "Discovery session not found." });

            return Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { message = exception.Message });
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

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> AddMessage(
    Guid id,
    [FromBody] AddDiscoveryMessageRequest request,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var errors = AddDiscoveryMessageRequestValidator.Validate(request);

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
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    message = "The Discovery Agent is currently unavailable."
                });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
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

    [Authorize(
    AuthenticationSchemes =
        AgentApiKeyAuthenticationHandler.SchemeName)]
    [HttpPost("{id:guid}/assistant-messages")]
    public async Task<IActionResult> AddAssistantMessage(
    Guid id,
    [FromBody] AddAssistantDiscoveryMessageRequest request,
    CancellationToken cancellationToken)
    {
        var errors =
            AddAssistantDiscoveryMessageRequestValidator.Validate(request);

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
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPost("{id:guid}/voice/start")]
    public async Task<IActionResult> StartVoiceSession(
    Guid id,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var response = await _startVoiceSessionService.StartAsync(
                id,
                userId,
                cancellationToken);

            if (response is null)
            {
                return NotFound(new
                {
                    message = "Discovery session not found."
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
                    message = "Discovery session not found."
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
    [HttpPost("{id:guid}/voice/messages")]
    public async Task<IActionResult> PersistVoiceMessage(
    Guid id,
    [FromBody] PersistDiscoveryVoiceMessageRequest request,
    CancellationToken cancellationToken)
    {
        var errors =
            PersistDiscoveryVoiceMessageRequestValidator.Validate(request);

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
                    message = "Discovery session not found."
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

    [Authorize(
    AuthenticationSchemes =
        VoiceWorkerApiKeyAuthenticationHandler.SchemeName)]
    [HttpPost("{id:guid}/voice/progress")]
    public async Task<IActionResult> UpdateVoiceProgress(
    Guid id,
    [FromBody] UpdateDiscoveryVoiceProgressRequest request,
    CancellationToken cancellationToken)
    {
        var errors =
            UpdateDiscoveryVoiceProgressRequestValidator.Validate(request);

        if (errors.Count > 0)
            return BadRequest(new { errors });

        try
        {
            var response = await _updateVoiceProgressService.UpdateAsync(
                id,
                request,
                cancellationToken);

            if (response is null)
            {
                return NotFound(new
                {
                    message = "Discovery session not found."
                });
            }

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
                    message = "The Discovery Agent is currently unavailable."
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

}
