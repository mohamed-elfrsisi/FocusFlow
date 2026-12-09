namespace FocusFlow.BLL.Exceptions;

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
