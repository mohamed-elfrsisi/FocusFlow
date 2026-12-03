namespace FocusFlow.BLL.Models;

public record FileUpload(string FileName, string ContentType, long Length, Stream Content);
public record FileDownloadResult(Stream Content, string ContentType, string FileName);
