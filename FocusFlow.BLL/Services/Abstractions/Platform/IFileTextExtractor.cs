namespace FocusFlow.BLL.Services.Abstractions.Platform;

public interface IFileTextExtractor
{
    /// <summary>Returns the readable text of a stored file, or null when the type is not readable (e.g. images).</summary>
    Task<string?> ExtractAsync(string absolutePath, string fileType, int maxChars, CancellationToken cancellationToken = default);
}
