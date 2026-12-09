namespace FocusFlow.BLL.Exceptions;

public class ForbiddenException : AppException
{
    public ForbiddenException(string message = "You are not allowed to perform this action.", string code = "forbidden") : base(code, message)
    {
    }
}
