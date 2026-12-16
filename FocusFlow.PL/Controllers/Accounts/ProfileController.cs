using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
namespace FocusFlow.PL.Controllers.Accounts;

[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly IProfileService _profile;

    public ProfileController(IProfileService profile)
    {
        _profile = profile;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => Ok(await _profile.GetProfileAsync(User.GetUserId(), cancellationToken));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
        => Ok(await _profile.UpdateProfileAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("picture")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 3 * 1024 * 1024)]
    public async Task<IActionResult> UploadPicture([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new ValidationException("Choose a picture to upload.", new { field = "file" });
        }

        await using var stream = file.OpenReadStream();
        var upload = new FileUpload(file.FileName, file.ContentType, file.Length, stream);
        return Ok(await _profile.UploadPictureAsync(User.GetUserId(), upload, cancellationToken));
    }

    [HttpGet("picture/{userId}")]
    public async Task<IActionResult> GetPicture(string userId, CancellationToken cancellationToken)
    {
        var file = await _profile.GetPictureAsync(userId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        await _profile.DeleteAccountAsync(User.GetUserId(), request, cancellationToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
