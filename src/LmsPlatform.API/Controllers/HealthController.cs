using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    private readonly IAppDbContext _db;

    public HealthController(IAppDbContext db) => _db = db;

    // عام: بدون تفاصيل داخلية (لا أسماء سيرفر ولا رسائل أخطاء)
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        bool dbUp;
        try
        {
            dbUp = await _db.Database.CanConnectAsync(ct);
        }
        catch
        {
            dbUp = false;
        }

        var body = new
        {
            status = dbUp ? "Healthy" : "Unhealthy",
            database = dbUp ? "Up" : "Down",
            time = DateTime.UtcNow
        };

        return dbUp ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }
}