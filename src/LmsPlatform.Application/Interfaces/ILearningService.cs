using LmsPlatform.Application.DTOs.StudentCourses;

namespace LmsPlatform.Application.Interfaces;

public interface ILearningService
{
    Task<LearnDto> GetLearnAsync(int courseId, CancellationToken ct = default);
    Task<StudentHomeDto> GetHomeAsync(CancellationToken ct = default);
}