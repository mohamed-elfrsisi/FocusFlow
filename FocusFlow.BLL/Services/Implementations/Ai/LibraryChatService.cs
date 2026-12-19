using System.Globalization;
using System.Text.Json;

namespace FocusFlow.BLL.Services.Implementations.Ai;

public sealed class LibraryChatService : ILibraryChatService
{
    private const int MaxFileChars = 12000;
    private const int MaxQuestionChars = 500;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;
    private readonly IFileTextExtractor _extractor;
    private readonly IAiService _ai;
    private readonly IAiQuotaService _quota;
    private readonly AiOptions _options;

    public LibraryChatService(
        IUnitOfWork uow,
        IFileStorage storage,
        IFileTextExtractor extractor,
        IAiService ai,
        IAiQuotaService quota,
        IOptions<AiOptions> options)
    {
        _uow = uow;
        _storage = storage;
        _extractor = extractor;
        _ai = ai;
        _quota = quota;
        _options = options.Value;
    }

    public async Task<AiLibraryChatDto?> AskAsync(string userId, int itemId, AiLibraryChatRequest request, CancellationToken cancellationToken = default)
    {
        var question = (request.Question ?? string.Empty).Trim();
        if (question.Length == 0)
        {
            throw new ValidationException("Question is required.", new { field = "question" });
        }

        if (question.Length > MaxQuestionChars)
        {
            question = question[..MaxQuestionChars];
        }

        // Ownership check: a user can only chat about their own files.
        var item = await _uow.Library.GetOwnedAsync(userId, itemId, cancellationToken)
            ?? throw new NotFoundException("Library item not found.");

        if (!_quota.TryConsume(userId, _options.DailyQuotaPerUser, out _))
        {
            throw new AiQuotaExceededException();
        }

        var content = await _extractor.ExtractAsync(
            _storage.GetAbsolutePath(item.FilePath), item.FileType, MaxFileChars, cancellationToken);

        var prompt = JsonSerializer.Serialize(new
        {
            fileName = item.ItemName,
            fileType = item.FileType,
            fileSize = item.FileSize,
            uploadedAt = item.UploadedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            contentAvailable = content is not null,
            content = content ?? string.Empty,
            question
        }, Json);

        var answer = await _ai.AskAsync(AiPromptTemplates.LibraryChatSystem, prompt, cancellationToken, matchUserLanguage: true);
        return string.IsNullOrWhiteSpace(answer) ? null : new AiLibraryChatDto(answer.Trim(), content is not null);
    }
}
