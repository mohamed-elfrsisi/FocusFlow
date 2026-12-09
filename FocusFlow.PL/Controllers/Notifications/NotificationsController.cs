namespace FocusFlow.PL.Controllers.Notifications;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] bool unreadOnly, CancellationToken cancellationToken)
        => Ok(await _notifications.GetNotificationsAsync(User.GetUserId(), unreadOnly, cancellationToken));

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken)
    {
        await _notifications.MarkReadAsync(User.GetUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await _notifications.MarkAllReadAsync(User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
