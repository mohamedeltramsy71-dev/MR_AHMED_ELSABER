using System.Security.Claims;
using LmsPlatform.Application.Common;
using Microsoft.AspNetCore.SignalR;

namespace LmsPlatform.API.Hubs;

public class HubRateLimitFilter : IHubFilter
{
    private readonly HubRateLimiter _limiter;

    public HubRateLimitFilter(HubRateLimiter limiter) => _limiter = limiter;

    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var raw = invocationContext.Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (int.TryParse(raw, out var userId) && !_limiter.TryAcquire(invocationContext.HubMethodName, userId))
            throw new HubException($"{ErrorCodes.RateLimited}: عدد كبير من الطلبات، حاول بعد قليل");

        return await next(invocationContext);
    }
}