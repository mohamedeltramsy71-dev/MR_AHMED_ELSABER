namespace LmsPlatform.Domain.Enums;

public enum NotificationType : byte
{
    StudentEnrolled = 1,
    ChatMessage = 2,
    NoteRequested = 3,
    NoteDelivered = 4,
    NoteRejected = 5,
    CertificateAvailable = 6,
    CertificateClaimed = 7,
    AccountCreated = 8,
    ReviewRequested = 9,
    ReviewSubmitted = 10
}