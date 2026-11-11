namespace LmsPlatform.Application.Common.Exceptions;

public class AppException : Exception
{
    public string Code { get; }
    public int StatusCode { get; }
    public IDictionary<string, object?>? Extensions { get; }

    public AppException(string code, string message, int statusCode = 400,
        IDictionary<string, object?>? extensions = null) : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        Extensions = extensions;
    }
}