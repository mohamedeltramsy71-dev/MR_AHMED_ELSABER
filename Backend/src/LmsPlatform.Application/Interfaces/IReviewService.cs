using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Reviews;

namespace LmsPlatform.Application.Interfaces;

public interface IReviewService
{
    Task<MyReviewDto> GetMineAsync(int courseId, CancellationToken ct = default);
    Task<ReviewDto> CreateAsync(int courseId, UpsertReviewRequest request, CancellationToken ct = default);
    Task<ReviewDto> UpdateAsync(int courseId, UpsertReviewRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PendingReviewDto>> GetPendingAsync(CancellationToken ct = default);

    Task<PagedResult<TeacherReviewDto>> SearchAsync(ReviewFilter filter, CancellationToken ct = default);
    Task<ReviewSummaryDto> GetSummaryAsync(int? courseId, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task MarkSeenAsync(int id, CancellationToken ct = default);
    Task<int> MarkAllSeenAsync(int? courseId, CancellationToken ct = default);

    // عام: بدون تسجيل دخول
    Task<PagedResult<PublicReviewDto>> SearchPublicAsync(PublicReviewFilter filter, CancellationToken ct = default);
    Task<PublicReviewSummaryDto> GetPublicSummaryAsync(int? courseId, CancellationToken ct = default);
}