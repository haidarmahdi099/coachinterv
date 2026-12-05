using CoachInterv.Application.Features.CandidateProfiles.UpdateProfile;
using CoachInterv.Application.Interfaces.CandidateProfile;
using CoachInterv.Application.Interfaces.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CoachInterv.API.Controllers;

[ApiController]
[Route("api/candidate-profile")]
[Authorize]
public class CandidateProfilesController : ControllerBase
{
    private readonly IGetCandidateProfileService _getProfileService;
    private readonly IUpdateCandidateProfileService _updateProfileService;
    private readonly IConfirmCandidateProfileService _confirmProfileService;


    public CandidateProfilesController(
        IGetCandidateProfileService getProfileService,
        IUpdateCandidateProfileService updateProfileService,
        IConfirmCandidateProfileService confirmProfileService)
    {
        _getProfileService = getProfileService;
        _updateProfileService = updateProfileService;
        _confirmProfileService = confirmProfileService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProfile(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var profile = await _getProfileService.GetAsync(
            userId,
            cancellationToken);

        if (profile is null)
        {
            return NotFound(new
            {
                message = "Candidate profile not found."
            });
        }

        return Ok(profile);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile(
    [FromBody] UpdateCandidateProfileRequest request,
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }
        var errors = UpdateCandidateProfileRequestValidator.Validate(request);

        if (errors.Count > 0)
        {
            return BadRequest(new
            {
                errors
            });
        }

        var response = await _updateProfileService.UpdateAsync(
            userId,
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmProfile(
    CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized();
        }

        var response = await _confirmProfileService.ConfirmAsync(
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
}