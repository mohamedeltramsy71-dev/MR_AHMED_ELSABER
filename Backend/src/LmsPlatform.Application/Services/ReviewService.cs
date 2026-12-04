using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Reviews;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class ReviewService : IReviewService
{
    private sealed record EnrollmentInfo(int Id, DateTime? CompletedAt);

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly INotificationService _notifications;

    public ReviewService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock,
        INotificationService notifications)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _notifications = notifications;
    }

    // ---------- الطالب ----------

    public async Task<MyReviewDto> GetMineAsync(int courseId, CancellationToken ct = default)
    {
        var e = await GetEnrollmentAsync(courseId, ct);

        var review = await _db.CourseReviews.AsNoTracking()
            .Where(r => r.EnrollmentId == e.Id)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                CourseId = r.CourseId,
                Rating = r.Rating,
                ContentRating = r.ContentRating,
                ExplanationRating = r.ExplanationRating,
                LikedText = r.LikedText,
                ImproveText = r.ImproveText,
                WouldRecommend = r.WouldRecommend,
                IsAnonymous = r.IsAnonymous,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);

        return new MyReviewDto { CanReview = e.CompletedAt != null, Review = review };
    }

    public async Task<ReviewDto> CreateAsync(int courseId, UpsertReviewRequest r, CancellationToken ct = default)
    {
        var e = await GetEnrollmentAsync(courseId, ct);

        if (e.CompletedAt == null)
            throw new ConflictException(ErrorCodes.ReviewNotAllowed, "يمكنك تقييم الكورس بعد إنهائه فقط");

        if (await _db.CourseReviews.AnyAsync(x => x.EnrollmentId == e.Id, ct))
            throw new ConflictException(ErrorCodes.ReviewAlreadyExists, "قدّمت تقييمك لهذا الكورس بالفعل، يمكنك تعديله");

        var review = new CourseReview
        {
            EnrollmentId = e.Id,
            CourseId = courseId,
            StudentId = _current.UserId,
            CreatedAt = _clock.UtcNow
        };
        Apply(review, r);

        _db.CourseReviews.Add(review);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // سباق: الفهرس الفريد على EnrollmentId يضمن تقييمًا واحدًا
            _db.CourseReviews.Remove(review);
            throw new ConflictException(ErrorCodes.ReviewAlreadyExists, "قدّمت تقييمك لهذا الكورس بالفعل، يمكنك تعديله");
        }

        await NotifyTeacherAsync(review, ct);
        return ToDto(review);
    }

    public async Task<ReviewDto> UpdateAsync(int courseId, UpsertReviewRequest r, CancellationToken ct = default)
    {
        var e = await GetEnrollmentAsync(courseId, ct);

        var review = await _db.CourseReviews.FirstOrDefaultAsync(x => x.EnrollmentId == e.Id, ct)
            ?? throw new NotFoundException("لا يوجد تقييم لهذا الكورس");

        Apply(review, r);
        review.UpdatedAt = _clock.UtcNow;
        review.TeacherSeenAt = null; // التعديل يظهر عند المدرس كتقييم جديد

        await _db.SaveChangesAsync(ct);
        return ToDto(review);
    }

    public async Task<IReadOnlyList<PendingReviewDto>> GetPendingAsync(CancellationToken ct = default)
    {
        var sid = _current.UserId;

        return await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == sid && e.CompletedAt != null && e.Course.IsPublished
                        && !_db.CourseReviews.Any(r => r.EnrollmentId == e.Id))
            .OrderByDescending(e => e.CompletedAt)
            .Select(e => new PendingReviewDto
            {
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                ThumbnailUrl = e.Course.ThumbnailUrl,
                CompletedAt = e.CompletedAt
            })
            .ToListAsync(ct);
    }

    // ---------- المدرس ----------

    public async Task<PagedResult<TeacherReviewDto>> SearchAsync(ReviewFilter f, CancellationToken ct = default)
    {
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 100);
        var tid = _current.UserId;

        // تقييمات الطالب المحذوف حذفًا ناعمًا تظل ظاهرة، وتقييمات الكورس المحذوف تُخفى
        var q = _db.CourseReviews.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.Course.TeacherId == tid && !r.Course.IsDeleted);

        if (f.CourseId.HasValue) q = q.Where(r => r.CourseId == f.CourseId);
        if (f.Rating.HasValue) q = q.Where(r => r.Rating == f.Rating);
        if (f.UnseenOnly) q = q.Where(r => r.TeacherSeenAt == null);
        if (f.From.HasValue) q = q.Where(r => r.CreatedAt >= f.From.Value.Date);
        if (f.To.HasValue) q = q.Where(r => r.CreatedAt < f.To.Value.Date.AddDays(1));

        if (f.HasComment == true)
            q = q.Where(r => (r.LikedText != null && r.LikedText != "")
                             || (r.ImproveText != null && r.ImproveText != ""));
        else if (f.HasComment == false)
            q = q.Where(r => (r.LikedText == null || r.LikedText == "")
                             && (r.ImproveText == null || r.ImproveText == ""));

        var total = await q.CountAsync(ct);

        var rows = await q
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.CourseId,
                CourseTitle = r.Course.Title,
                r.Rating,
                r.ContentRating,
                r.ExplanationRating,
                r.LikedText,
                r.ImproveText,
                r.WouldRecommend,
                r.CreatedAt,
                IsSeen = r.TeacherSeenAt != null,
                r.IsAnonymous,
                r.StudentId,
                StudentName = r.Student.FullName
            })
            .ToListAsync(ct);

        // التقييم المجهول: لا اسم ولا معرّف يخرجان من السيرفر
        var items = rows.Select(r => new TeacherReviewDto
        {
            Id = r.Id,
            CourseId = r.CourseId,
            CourseTitle = r.CourseTitle,
            Rating = r.Rating,
            ContentRating = r.ContentRating,
            ExplanationRating = r.ExplanationRating,
            LikedText = r.LikedText,
            ImproveText = r.ImproveText,
            WouldRecommend = r.WouldRecommend,
            CreatedAt = r.CreatedAt,
            IsSeen = r.IsSeen,
            Student = r.IsAnonymous ? null : new ReviewerDto { Id = r.StudentId, FullName = r.StudentName }
        }).ToList();

        return new PagedResult<TeacherReviewDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<ReviewSummaryDto> GetSummaryAsync(int? courseId, DateTime? from, DateTime? to,
        CancellationToken ct = default)
    {
        var tid = _current.UserId;

        var q = _db.CourseReviews.AsNoTracking().Where(r => r.Course.TeacherId == tid);
        if (courseId.HasValue) q = q.Where(r => r.CourseId == courseId);
        if (from.HasValue) q = q.Where(r => r.CreatedAt >= from.Value.Date);
        if (to.HasValue) q = q.Where(r => r.CreatedAt < to.Value.Date.AddDays(1));

        var summary = new ReviewSummaryDto
        {
            Count = await q.CountAsync(ct),
            Distribution = Enumerable.Range(1, 5).ToDictionary(i => i, _ => 0)
        };

        if (summary.Count == 0) return summary;

        summary.AverageRating = Round1(await q.AverageAsync(r => (double?)r.Rating, ct));
        summary.AvgContent = Round1(await q.AverageAsync(r => (double?)r.ContentRating, ct));
        summary.AvgExplanation = Round1(await q.AverageAsync(r => (double?)r.ExplanationRating, ct));

        var answered = await q.CountAsync(r => r.WouldRecommend != null, ct);
        if (answered > 0)
        {
            var yes = await q.CountAsync(r => r.WouldRecommend == true, ct);
            summary.RecommendPercent = Math.Round(yes * 100m / answered, 1);
        }

        var dist = await q.GroupBy(r => (int)r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        foreach (var d in dist) summary.Distribution[d.Rating] = d.Count;

        var months = await q.GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Avg = g.Average(r => (double)r.Rating) })
            .ToListAsync(ct);
        summary.MonthlyTrend = months
            .OrderBy(m => m.Year).ThenBy(m => m.Month)
            .Select(m => new MonthlyTrendDto
            {
                Month = $"{m.Year}-{m.Month:00}",
                Count = m.Count,
                Average = Math.Round(m.Avg, 1)
            }).ToList();

        var perCourse = await q.GroupBy(r => new { r.CourseId, r.Course.Title })
            .Select(g => new { g.Key.CourseId, g.Key.Title, Count = g.Count(), Avg = g.Average(r => (double)r.Rating) })
            .ToListAsync(ct);
        summary.PerCourse = perCourse
            .OrderByDescending(c => c.Count)
            .Select(c => new CourseRatingDto
            {
                CourseId = c.CourseId,
                Title = c.Title,
                Count = c.Count,
                Average = Math.Round(c.Avg, 1)
            }).ToList();

        return summary;
    }

    public async Task MarkSeenAsync(int id, CancellationToken ct = default)
    {
        var review = await _db.CourseReviews.Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("التقييم غير موجود");

        if (review.Course.TeacherId != _current.UserId) throw new ForbiddenException();

        if (review.TeacherSeenAt == null)
        {
            review.TeacherSeenAt = _clock.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<int> MarkAllSeenAsync(int? courseId, CancellationToken ct = default)
    {
        var tid = _current.UserId;

        var q = _db.CourseReviews.Where(r => r.Course.TeacherId == tid && r.TeacherSeenAt == null);
        if (courseId.HasValue) q = q.Where(r => r.CourseId == courseId);

        var unseen = await q.ToListAsync(ct);
        var now = _clock.UtcNow;
        foreach (var r in unseen) r.TeacherSeenAt = now;

        await _db.SaveChangesAsync(ct);
        return unseen.Count;
    }
    // ---------- عام (بدون تسجيل دخول) ----------

    // تقييمات الكورسات المنشورة وغير المحذوفة فقط (الكورس المخفي لا تظهر تقييماته للزوار)
    private IQueryable<CourseReview> PublicReviews()
        => _db.CourseReviews.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.Course.IsPublished && !r.Course.IsDeleted);

    public async Task<PagedResult<PublicReviewDto>> SearchPublicAsync(PublicReviewFilter f,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 50);

        // القائمة: التقييمات التي فيها تعليق فقط (حتى السلبية)
        var q = PublicReviews().Where(r => (r.LikedText != null && r.LikedText != "")
                                           || (r.ImproveText != null && r.ImproveText != ""));

        if (f.CourseId.HasValue) q = q.Where(r => r.CourseId == f.CourseId);
        if (f.Rating.HasValue) q = q.Where(r => r.Rating == f.Rating);

        var total = await q.CountAsync(ct);

        var rows = await q
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.CourseId,
                CourseTitle = r.Course.Title,
                r.Rating,
                r.ContentRating,
                r.ExplanationRating,
                r.LikedText,
                r.ImproveText,
                r.WouldRecommend,
                r.CreatedAt,
                r.IsAnonymous,
                StudentName = r.Student.FullName,
                StudentDeleted = r.Student.IsDeleted
            })
            .ToListAsync(ct);

        // المجهول (أو حساب محذوف): "طالب" بدون أي معرّف
        var items = rows.Select(r => new PublicReviewDto
        {
            Id = r.Id,
            CourseId = r.CourseId,
            CourseTitle = r.CourseTitle,
            Rating = r.Rating,
            ContentRating = r.ContentRating,
            ExplanationRating = r.ExplanationRating,
            LikedText = r.LikedText,
            ImproveText = r.ImproveText,
            WouldRecommend = r.WouldRecommend,
            CreatedAt = r.CreatedAt,
            ReviewerName = r.IsAnonymous || r.StudentDeleted ? "طالب" : r.StudentName
        }).ToList();

        return new PagedResult<PublicReviewDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<PublicReviewSummaryDto> GetPublicSummaryAsync(int? courseId, CancellationToken ct = default)
    {
        var q = PublicReviews();
        if (courseId.HasValue) q = q.Where(r => r.CourseId == courseId);

        var summary = new PublicReviewSummaryDto
        {
            Count = await q.CountAsync(ct),
            Distribution = Enumerable.Range(1, 5).ToDictionary(i => i, _ => 0)
        };

        if (summary.Count == 0) return summary;

        // المتوسط على كل التقييمات (بتعليق وبدونه)
        summary.CommentsCount = await q.CountAsync(r => (r.LikedText != null && r.LikedText != "")
                                                        || (r.ImproveText != null && r.ImproveText != ""), ct);
        summary.AverageRating = Round1(await q.AverageAsync(r => (double?)r.Rating, ct));
        summary.AvgContent = Round1(await q.AverageAsync(r => (double?)r.ContentRating, ct));
        summary.AvgExplanation = Round1(await q.AverageAsync(r => (double?)r.ExplanationRating, ct));

        var answered = await q.CountAsync(r => r.WouldRecommend != null, ct);
        if (answered > 0)
        {
            var yes = await q.CountAsync(r => r.WouldRecommend == true, ct);
            summary.RecommendPercent = Math.Round(yes * 100m / answered, 1);
        }

        var dist = await q.GroupBy(r => (int)r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        foreach (var d in dist) summary.Distribution[d.Rating] = d.Count;

        return summary;
    }
    // ---------- Helpers ----------

    // إشعار المدرس (موقع + إيميل). التقييم المجهول: لا اسم في النص إطلاقًا
    private async Task NotifyTeacherAsync(CourseReview review, CancellationToken ct)
    {
        var course = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == review.CourseId)
            .Select(c => new { c.TeacherId, c.Title })
            .FirstOrDefaultAsync(ct);

        if (course is null) return;

        string? studentName = null;
        if (!review.IsAnonymous)
        {
            studentName = await _db.Users.AsNoTracking()
                .Where(u => u.Id == review.StudentId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync(ct);
        }

        var (title, body) = NotificationTexts.ReviewSubmitted(course.Title, review.Rating,
            studentName, review.LikedText, review.ImproveText);

        await _notifications.NotifyAsync(course.TeacherId, NotificationType.ReviewSubmitted, title, body,
            relatedEntityType: "Review", relatedEntityId: review.Id,
            actionUrl: "/teacher/reviews",
            sendEmail: true, emailTemplate: "ReviewSubmitted", ct: ct);
    }

    private async Task<EnrollmentInfo> GetEnrollmentAsync(int courseId, CancellationToken ct)
    {
        var sid = _current.UserId;

        var e = await _db.Enrollments.AsNoTracking()
            .Where(x => x.StudentId == sid && x.CourseId == courseId && x.Course.IsPublished)
            .Select(x => new EnrollmentInfo(x.Id, x.CompletedAt))
            .FirstOrDefaultAsync(ct);

        if (e is not null) return e;

        var exists = await _db.Courses.AnyAsync(c => c.Id == courseId && c.IsPublished, ct);
        if (!exists) throw new NotFoundException("الكورس غير موجود");

        throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");
    }

    private static void Apply(CourseReview review, UpsertReviewRequest r)
    {
        review.Rating = (byte)r.Rating;
        review.ContentRating = r.ContentRating is null ? null : (byte)r.ContentRating.Value;
        review.ExplanationRating = r.ExplanationRating is null ? null : (byte)r.ExplanationRating.Value;
        review.LikedText = Clean(r.LikedText);
        review.ImproveText = Clean(r.ImproveText);
        review.WouldRecommend = r.WouldRecommend;
        review.IsAnonymous = r.IsAnonymous;
    }

    private static string? Clean(string? text)
    {
        var s = HtmlText.StripTags(text);
        return s.Length == 0 ? null : s;
    }

    private static double? Round1(double? v) => v is null ? null : Math.Round(v.Value, 1);

    private static ReviewDto ToDto(CourseReview r) => new()
    {
        Id = r.Id,
        CourseId = r.CourseId,
        Rating = r.Rating,
        ContentRating = r.ContentRating,
        ExplanationRating = r.ExplanationRating,
        LikedText = r.LikedText,
        ImproveText = r.ImproveText,
        WouldRecommend = r.WouldRecommend,
        IsAnonymous = r.IsAnonymous,
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt
    };
}