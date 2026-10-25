namespace LmsPlatform.Application.Common.Exceptions;

public class ValidationFailedException : AppException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationFailedException(IDictionary<string, string[]> errors)
        : base(ErrorCodes.ValidationError, "Validation failed", 400)
    {
        Errors = errors;
    }

    public ValidationFailedException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = new[] { message } }) { }
}