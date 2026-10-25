namespace LmsPlatform.Application.Common.Exceptions;

public class NotFoundException : AppException
{
    public NotFoundException(string message = "المورد غير موجود")
        : base(ErrorCodes.NotFound, message, 404) { }
}