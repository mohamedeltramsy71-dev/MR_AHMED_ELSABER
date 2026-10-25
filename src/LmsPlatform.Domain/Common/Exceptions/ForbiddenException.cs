namespace LmsPlatform.Application.Common.Exceptions;

public class ForbiddenException : AppException
{
    public ForbiddenException(string code = ErrorCodes.Forbidden, string message = "غير مسموح")
        : base(code, message, 403) { }
}