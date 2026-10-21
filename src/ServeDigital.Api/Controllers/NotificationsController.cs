using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServeDigital.Application.Notifications.Commands.MarkAllNotificationsRead;
using ServeDigital.Application.Notifications.Commands.MarkNotificationRead;
using ServeDigital.Application.Notifications.Queries.GetNotifications;
using System.Security.Claims;

namespace ServeDigital.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly GetNotificationsHandler _getNotificationsHandler;
    private readonly MarkNotificationReadHandler _markReadHandler;
    private readonly MarkAllNotificationsReadHandler _markAllReadHandler;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        GetNotificationsHandler getNotificationsHandler,
        MarkNotificationReadHandler markReadHandler,
        MarkAllNotificationsReadHandler markAllReadHandler,
        ILogger<NotificationsController> logger)
    {
        _getNotificationsHandler = getNotificationsHandler;
        _markReadHandler = markReadHandler;
        _markAllReadHandler = markAllReadHandler;
        _logger = logger;
    }

    /// <summary>Lists notifications for the authenticated user.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetNotificationsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool? onlyUnread = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized();

        var query = new GetNotificationsQuery(userId, onlyUnread, page, pageSize);
        var result = await _getNotificationsHandler.HandleAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Marks a specific notification as read.</summary>
    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized();

        try
        {
            await _markReadHandler.HandleAsync(new MarkNotificationReadCommand(id, userId), cancellationToken);
            return Ok(new { success = true });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning("Notification not found: {Message}", ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Mark notification error: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Marks all notifications for the authenticated user as read.</summary>
    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            return Unauthorized();

        await _markAllReadHandler.HandleAsync(new MarkAllNotificationsReadCommand(userId), cancellationToken);
        return Ok(new { success = true });
    }

    private Guid GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idStr, out var id) ? id : Guid.Empty;
    }
}
