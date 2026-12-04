namespace FocusFlow.BLL.Services.Implementation;

public class LibraryService : ILibraryService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg"
    };

    private static readonly Dictionary<string, HashSet<string>> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = new(StringComparer.OrdinalIgnoreCase) { "application/pdf" },
        [".docx"] = new(StringComparer.OrdinalIgnoreCase) { "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
        [".pptx"] = new(StringComparer.OrdinalIgnoreCase) { "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
        [".xlsx"] = new(StringComparer.OrdinalIgnoreCase) { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
        [".txt"] = new(StringComparer.OrdinalIgnoreCase) { "text/plain" },
        [".png"] = new(StringComparer.OrdinalIgnoreCase) { "image/png" },
        [".jpg"] = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg" },
        [".jpeg"] = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg" }
    };

    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IFileStorage _storage;
    private readonly AppOptions _options;

    public LibraryService(IUnitOfWork uow, IClock clock, IFileStorage storage, IOptions<AppOptions> options)
    {
        _uow = uow;
        _clock = clock;
        _storage = storage;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<LibraryItemDto>> GetItemsAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var items = await _uow.Library.GetForUserAsync(userId, cancellationToken);
            return items.Select(LibraryMapper.ToDto).ToList();
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Validates and saves an uploaded file for the user.
    /// </summary>
    public async Task<LibraryItemDto> UploadAsync(string userId, string name, FileUpload file, CancellationToken cancellationToken = default)
    {
        try
        {
            var itemName = string.IsNullOrWhiteSpace(name)
                ? Path.GetFileNameWithoutExtension(file.FileName)
                : name;
            itemName = InputValidator.RequiredText(itemName, "Item name", 1, 150);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                throw new ValidationException("Allowed file types are PDF, DOCX, PPTX, XLSX, TXT, PNG, JPG and JPEG.", new { field = "file" });
            }

            var maxBytes = _options.MaxUploadMb * 1024L * 1024L;
            if (file.Length <= 0 || file.Length > maxBytes)
            {
                throw new ValidationException($"The file must be larger than 0 bytes and no more than {_options.MaxUploadMb} MB.", new { field = "file" });
            }

            if (!string.IsNullOrWhiteSpace(file.ContentType) &&
                AllowedContentTypes.TryGetValue(extension, out var types) &&
                !types.Contains(file.ContentType))
            {
                throw new ValidationException("The file content type does not match its extension.", new { field = "file" });
            }

            var path = await _storage.SaveLibraryFileAsync(userId, file, cancellationToken);
            var item = new LibraryItem
            {
                UserId = userId,
                ItemName = itemName,
                FilePath = path,
                FileType = extension.TrimStart('.'),
                FileSize = file.Length,
                UploadedAt = _clock.UtcNow
            };

            try
            {
                await _uow.Library.AddAsync(item, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                await _storage.DeleteAsync(path, cancellationToken);
                throw;
            }

            return LibraryMapper.ToDto(item);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<LibraryItemDto> RenameAsync(string userId, int itemId, RenameLibraryItemRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var item = await _uow.Library.GetOwnedAsync(userId, itemId, cancellationToken)
                ?? throw new NotFoundException("Library item not found.");
            item.ItemName = InputValidator.RequiredText(request.Name, "Item name", 1, 150);
            await _uow.SaveChangesAsync(cancellationToken);
            return LibraryMapper.ToDto(item);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<FileDownloadResult> DownloadAsync(string userId, int itemId, CancellationToken cancellationToken = default)
    {
        try
        {
            var item = await _uow.Library.GetOwnedAsync(userId, itemId, cancellationToken)
                ?? throw new NotFoundException("Library item not found.");
            var fileName = item.ItemName.EndsWith($".{item.FileType}", StringComparison.OrdinalIgnoreCase)
                ? item.ItemName
                : $"{item.ItemName}.{item.FileType}";
            var result = await _storage.OpenReadAsync(item.FilePath, _storage.GetContentType(fileName), fileName, cancellationToken)
                ?? throw new NotFoundException("The stored file could not be found.");
            return result;
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task DeleteAsync(string userId, int itemId, CancellationToken cancellationToken = default)
    {
        try
        {
            var item = await _uow.Library.GetOwnedAsync(userId, itemId, cancellationToken)
                ?? throw new NotFoundException("Library item not found.");
            var path = item.FilePath;
            _uow.Library.Remove(item);
            await _uow.SaveChangesAsync(cancellationToken);
            await _storage.DeleteAsync(path, cancellationToken);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }
}
