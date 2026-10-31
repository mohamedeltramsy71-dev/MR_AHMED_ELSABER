using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

public class TestNotificationRequest
{
    public string Title { get; set; } = "إشعار تجريبي";
    public string Body { get; set; } = "ده إشعار لحظي للتجربة";
}

[ApiController]
[Route("api/dev")]
[Authorize]
public class DevController : ControllerBase
{
    private readonly INotificationService _notifications;
    private readonly ICurrentUser _current;
    private readonly IWebHostEnvironment _env;

    public DevController(INotificationService notifications, ICurrentUser current, IWebHostEnvironment env)
    {
        _notifications = notifications;
        _current = current;
        _env = env;
    }

    [HttpPost("test-notification")]
    public async Task<IActionResult> TestNotification(TestNotificationRequest request, CancellationToken ct)
    {
        if (!_env.IsDevelopment()) return NotFound();

        await _notifications.NotifyAsync(_current.UserId, NotificationType.AccountCreated,
            request.Title, request.Body, actionUrl: "/dev", ct: ct);

        return NoContent();
    }
}