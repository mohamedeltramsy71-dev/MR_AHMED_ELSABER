namespace LmsPlatform.Application.Common;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string AccountDisabled = "ACCOUNT_DISABLED";
    public const string AccountLocked = "ACCOUNT_LOCKED";
    public const string Forbidden = "FORBIDDEN";
    public const string LevelMismatch = "LEVEL_MISMATCH";
    public const string CourseNotPublished = "COURSE_NOT_PUBLISHED";
    public const string NotEnrolled = "NOT_ENROLLED";
    public const string UsernameTaken = "USERNAME_TAKEN";
    public const string LevelInUse = "LEVEL_IN_USE";
    public const string AttemptsExceeded = "ATTEMPTS_EXCEEDED";
    public const string AttemptAlreadySubmitted = "ATTEMPT_ALREADY_SUBMITTED";
    public const string QuizHasAttempts = "QUIZ_HAS_ATTEMPTS";
    public const string NoteAlreadyPending = "NOTE_ALREADY_PENDING";
    public const string CertNotAvailable = "CERT_NOT_AVAILABLE";
    public const string CourseIncomplete = "COURSE_INCOMPLETE";
    public const string InvalidAccessCode = "INVALID_ACCESS_CODE";
    public const string AccessCodeLocked = "ACCESS_CODE_LOCKED";
    public const string ReviewNotAllowed = "REVIEW_NOT_ALLOWED";
    public const string ReviewAlreadyExists = "REVIEW_ALREADY_EXISTS";
    public const string ReviewRequired = "REVIEW_REQUIRED";
    public const string NotFound = "NOT_FOUND";
    public const string FileTooLarge = "FILE_TOO_LARGE";
    public const string FileTypeNotAllowed = "FILE_TYPE_NOT_ALLOWED";
    public const string RateLimited = "RATE_LIMITED";
}