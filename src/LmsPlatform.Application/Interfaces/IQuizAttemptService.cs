using LmsPlatform.Application.DTOs.Quizzes;

namespace LmsPlatform.Application.Interfaces;

public interface IQuizAttemptService
{
    Task<StudentQuizDto> GetForStudentAsync(int quizId, CancellationToken ct = default);
    Task<StartAttemptResponse> StartAsync(int quizId, CancellationToken ct = default);
    Task<AttemptResultDto> SubmitAsync(int attemptId, SubmitAttemptRequest request, CancellationToken ct = default);
    Task<AttemptResultDto> GetResultAsync(int attemptId, CancellationToken ct = default);
}