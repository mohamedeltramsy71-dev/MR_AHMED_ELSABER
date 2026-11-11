using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Profile;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileController : ControllerBase
{
    private const long AvatarRequestLimit = 3L * 1024 * 1024;

    private readonly IProfileService _profile;

    public ProfileController(IProfileService profile) => _profile = profile;

    [HttpGet]
    public async Task<ActionResult<ProfileDto>> Get(CancellationToken ct)
        => Ok(await _profile.GetAsync(ct));

    [HttpPut]
    public async Task<ActionResult<ProfileDto>> Update(UpdateProfileRequest request, CancellationToken ct)
        => Ok(await _profile.UpdateAsync(request, ct));

    [HttpPost("avatar")]
    [RequestSizeLimit(AvatarRequestLimit)]
    public async Task<IActionResult> Avatar(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new ValidationFailedException("file", "الصورة مطلوبة");

        await using var stream = file.OpenReadStream();
        var url = await _profile.SetAvatarAsync(stream, file.FileName, file.ContentType, ct);

        return Ok(new { avatarUrl = url });
    }
}