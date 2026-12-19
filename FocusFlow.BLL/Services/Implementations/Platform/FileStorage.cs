namespace FocusFlow.BLL.Services.Implementations.Platform;

public class FileStorage : IFileStorage
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pdf"] = "application/pdf",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ["xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ["txt"] = "text/plain",
        ["png"] = "image/png",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["gif"] = "image/gif",
        ["webp"] = "image/webp",
        ["mp3"] = "audio/mpeg",
        ["wav"] = "audio/wav",
        ["ogg"] = "audio/ogg",
        ["m4a"] = "audio/mp4",
        ["webm"] = "audio/webm",
        ["mp4"] = "video/mp4",
        ["zip"] = "application/zip",
        ["csv"] = "text/csv",
        ["doc"] = "application/msword",
        ["xls"] = "application/vnd.ms-excel",
        ["ppt"] = "application/vnd.ms-powerpoint"
    };

    private readonly string _root;

    public FileStorage(IOptions<FileStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveLibraryFileAsync(string userId, FileUpload upload, CancellationToken cancellationToken = default)
    {
        try
        {
            var extension = GetExtension(upload.FileName);
            var relative = $"library/{userId}/{Guid.NewGuid():N}{extension}";
            var absolute = GetAbsolutePath(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
            await using var stream = new FileStream(absolute, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await upload.Content.CopyToAsync(stream, cancellationToken);
            return relative;
        }
        catch (AppException)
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

    public async Task<string> SaveAvatarAsync(string userId, FileUpload upload, CancellationToken cancellationToken = default)
    {
        try
        {
            var extension = GetExtension(upload.FileName);
            var relative = $"avatars/{userId}{extension}";
            var absolute = GetAbsolutePath(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);

            foreach (var existing in Directory.GetFiles(Path.GetDirectoryName(absolute)!, $"{userId}.*"))
            {
                if (!string.Equals(existing, absolute, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(existing);
                }
            }

            await using var stream = new FileStream(absolute, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await upload.Content.CopyToAsync(stream, cancellationToken);
            return relative;
        }
        catch (AppException)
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

    public async Task<string> SaveCoverAsync(string userId, FileUpload upload, CancellationToken cancellationToken = default)
    {
        try
        {
            var extension = GetExtension(upload.FileName);
            var relative = $"covers/{userId}{extension}";
            var absolute = GetAbsolutePath(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);

            foreach (var existing in Directory.GetFiles(Path.GetDirectoryName(absolute)!, $"{userId}.*"))
            {
                if (!string.Equals(existing, absolute, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(existing);
                }
            }

            await using var stream = new FileStream(absolute, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await upload.Content.CopyToAsync(stream, cancellationToken);
            return relative;
        }
        catch (AppException)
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

    public async Task<string> SaveChatAttachmentAsync(FileUpload upload, CancellationToken cancellationToken = default)
    {
        try
        {
            var extension = GetExtension(upload.FileName);
            var relative = $"chat/{Guid.NewGuid():N}{extension}";
            var absolute = GetAbsolutePath(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute)!);
            await using var stream = new FileStream(absolute, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await upload.Content.CopyToAsync(stream, cancellationToken);
            return relative;
        }
        catch (AppException)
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

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return Task.CompletedTask;
            }

            var absolute = GetAbsolutePath(relativePath);
            if (File.Exists(absolute))
            {
                File.Delete(absolute);
            }

            return Task.CompletedTask;
        }
        catch (AppException)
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

    public Task<FileDownloadResult?> OpenReadAsync(string relativePath, string contentType, string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            var absolute = GetAbsolutePath(relativePath);
            if (!File.Exists(absolute))
            {
                return Task.FromResult<FileDownloadResult?>(null);
            }

            Stream stream = new FileStream(absolute, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            return Task.FromResult<FileDownloadResult?>(new FileDownloadResult(stream, contentType, fileName));
        }
        catch (AppException)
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

    public string GetContentType(string fileName)
    {
        try
        {
            var extension = GetExtension(fileName).TrimStart('.');
            return ContentTypes.GetValueOrDefault(extension, "application/octet-stream");
        }
        catch (AppException)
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

    public string GetAbsolutePath(string relativePath)
    {
        try
        {
            var normalized = relativePath.Replace('\\', '/').TrimStart('/');
            var absolute = Path.GetFullPath(Path.Combine(_root, normalized));
            var rootWithSeparator = _root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!absolute.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Invalid file path.");
            }

            return absolute;
        }
        catch (AppException)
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

    private static string GetExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension.Length <= 10 ? extension : string.Empty;
    }
}
