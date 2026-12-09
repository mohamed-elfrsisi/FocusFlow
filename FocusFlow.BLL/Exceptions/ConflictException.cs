namespace FocusFlow.BLL.Exceptions;

public class ConflictException : AppException
{
    public ConflictException(string message, string code = "conflict") : base(code, message)
    {
    }
}
