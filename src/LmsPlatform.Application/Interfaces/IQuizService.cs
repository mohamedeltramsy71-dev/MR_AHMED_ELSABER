using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.DTOs.Quizzes;

namespace LmsPlatform.Application.Interfaces;

public interface IQuizService
{
    Task<QuizDto> CreateAsync(int courseId, UpsertQuizRequest request, CancellationToken ct = default);
    Task<QuizDto> GetAsync(int id, CancellationToken ct = default);
    Task<QuizDto> UpdateAsync(int id, UpsertQuizRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task PublishAsync(int id, CancellationToken ct = default);
    Task UnpublishAsync(int id, CancellationToken ct = default);

    Task<QuestionDto> AddQuestionAsync(int quizId, UpsertQuestionRequest request, CancellationToken ct = default);
    Task<QuestionDto> UpdateQuestionAsync(int id, UpsertQuestionRequest request, CancellationToken ct = default);
    Task DeleteQuestionAsync(int id, CancellationToken ct = default);
    Task ReorderQuestionsAsync(int quizId, IReadOnlyList<ReorderItem> items, CancellationToken ct = default);

    Task<QuizAttemptsReportDto> GetAttemptsAsync(int quizId, int page, int pageSize, CancellationToken ct = default);
}