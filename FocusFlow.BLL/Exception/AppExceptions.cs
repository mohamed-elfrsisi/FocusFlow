namespace FocusFlow.BLL.Exception;

public abstract class AppException : System.Exception
{
    protected AppException(string code, string message, object? details = null) : base($":( {message}")
    {
        Code = code;
        Details = details;
    }

    public string Code { get; }
    public object? Details { get; }
}

public class ValidationException : AppException
{
    public ValidationException(string message, object? details = null) : base("validation_error", message, details)
    {
    }
}

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message = "Invalid credentials.", string code = "unauthorized") : base(code, message)
    {
    }
}

public class ForbiddenException : AppException
{
    public ForbiddenException(string message = "You are not allowed to perform this action.", string code = "forbidden") : base(code, message)
    {
    }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message = "The requested item was not found.") : base("not_found", message)
    {
    }
}

public class ConflictException : AppException
{
    public ConflictException(string message, string code = "conflict") : base(code, message)
    {
    }
}
