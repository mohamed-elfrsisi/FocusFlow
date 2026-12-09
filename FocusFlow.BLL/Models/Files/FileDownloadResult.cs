namespace FocusFlow.BLL.Models.Files;

public record FileDownloadResult(Stream Content, string ContentType, string FileName);
