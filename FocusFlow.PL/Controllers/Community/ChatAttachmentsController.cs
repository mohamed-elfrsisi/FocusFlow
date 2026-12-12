namespace FocusFlow.PL.Controllers.Community;

[ApiController]
[Authorize]
[Route("api/chat/attachments")]
public class ChatAttachmentsController : ControllerBase
{
    private const long MaxBytes = 20 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "png", "jpg", "jpeg", "gif", "webp",
        "mp3", "wav", "ogg", "m4a", "webm", "mp4",
        "pdf", "doc", "docx", "ppt", "pptx", "xls", "xlsx", "txt", "csv", "zip"
    };

    private readonly IFileStorage _files;

    public ChatAttachmentsController(IFileStorage files)
    {
        _files = files;
    }

    [HttpPost]
    [RequestSizeLimit(MaxBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxBytes)]
    public async Task<IActionResult> Upload([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationException("Choose a file to upload.", new { field = "file" });
        }

        if (file.Length > MaxBytes)
        {
            throw new ValidationException("Files must be 20 MB or smaller.", new { field = "file" });
        }

        var extension = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ValidationException("This file type is not allowed.", new { field = "file" });
        }

        await using var stream = file.OpenReadStream();
        var relative = await _files.SaveChatAttachmentAsync(
            new FileUpload(file.FileName, file.ContentType, file.Length, stream), cancellationToken);
        var storedName = Path.GetFileName(relative);
        var contentType = _files.GetContentType(storedName);
        var kind = contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ? "image"
            : contentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) || contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "audio"
            : "file";

        return StatusCode(StatusCodes.Status201Created, new
        {
            url = "/api/chat/attachments/" + storedName,
            name = file.FileName,
            kind,
            size = file.Length
        });
    }

    [HttpGet("{fileName}")]
    public async Task<IActionResult> Download(string fileName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Contains("..", StringComparison.Ordinal))
        {
            return NotFound();
        }

        var contentType = _files.GetContentType(fileName);
        var file = await _files.OpenReadAsync("chat/" + fileName, contentType, fileName, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        return File(file.Content, file.ContentType, enableRangeProcessing: true);
    }
}
