namespace FocusFlow.BLL.Models;

public record EmailJob(string To, string Subject, string HtmlBody);
public record EmailMessage(string To, string Subject, string HtmlBody);
