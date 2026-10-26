using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.Interfaces;

public interface ICurrentUser
{
    int UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
    bool IsTeacher { get; }
    bool IsStudent { get; }
}