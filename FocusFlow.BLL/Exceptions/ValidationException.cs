namespace FocusFlow.BLL.Exceptions;

public class ValidationException : AppException
{
    public ValidationException(string message, object? details = null) : base("validation_error", message, details)
    {
    }
}
