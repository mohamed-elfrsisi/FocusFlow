namespace FocusFlow.BLL.Models.Files;

public record FileUpload(string FileName, string ContentType, long Length, Stream Content);
