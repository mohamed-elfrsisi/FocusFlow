namespace FocusFlow.BLL.Exceptions;

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message = "Invalid credentials.", string code = "unauthorized") : base(code, message)
    {
    }
}
