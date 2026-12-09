namespace FocusFlow.PL.Controllers.Planning;

[ApiController]
[Authorize]
[Route("api/library")]
public class LibraryController : ControllerBase
{
    private readonly ILibraryService _library;

    public LibraryController(ILibraryService library)
    {
        _library = library;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => Ok(await _library.GetItemsAsync(User.GetUserId(), cancellationToken));

    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 25 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] string? name, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new ValidationException("Choose a file to upload.", new { field = "file" });
        }

        await using var stream = file.OpenReadStream();
        var upload = new FileUpload(file.FileName, file.ContentType, file.Length, stream);
        var item = await _library.UploadAsync(User.GetUserId(), name ?? string.Empty, upload, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, [FromBody] RenameLibraryItemRequest request, CancellationToken cancellationToken)
        => Ok(await _library.RenameAsync(User.GetUserId(), id, request, cancellationToken));

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var file = await _library.DownloadAsync(User.GetUserId(), id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _library.DeleteAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }
}
