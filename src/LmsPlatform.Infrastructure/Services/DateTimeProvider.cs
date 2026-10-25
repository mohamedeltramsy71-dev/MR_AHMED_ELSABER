using LmsPlatform.Application.Interfaces;

namespace LmsPlatform.Infrastructure.Services;

public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}