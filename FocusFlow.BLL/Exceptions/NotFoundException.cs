namespace FocusFlow.BLL.Exceptions;

public class NotFoundException : AppException
{
    public NotFoundException(string message = "The requested item was not found.") : base("not_found", message)
    {
    }
}
