namespace LmsPlatform.Application.DTOs.Reviews;

public class UpsertReviewRequest
{
    public int Rating { get; set; }
    public int? ContentRating { get; set; }
    public int? ExplanationRating { get; set; }
    public string? LikedText { get; set; }
    public string? ImproveText { get; set; }
    public bool? WouldRecommend { get; set; }
    public bool IsAnonymous { get; set; }
}

public class ReviewDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public int Rating { get; set; }
    public int? ContentRating { get; set; }
    public int? ExplanationRating { get; set; }
    public string? LikedText { get; set; }
    public string? ImproveText { get; set; }
    public bool? WouldRecommend { get; set; }
    public bool IsAnonymous { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class MyReviewDto
{
    public bool CanReview { get; set; }
    public ReviewDto? Review { get; set; }
}

public class PendingReviewDto
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public string? ThumbnailUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ReviewFilter
{
    public int? CourseId { get; set; }
    public int? Rating { get; set; }
    public bool? HasComment { get; set; }
    public bool UnseenOnly { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ReviewerDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
}

public class TeacherReviewDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public int Rating { get; set; }
    public int? ContentRating { get; set; }
    public int? ExplanationRating { get; set; }
    public string? LikedText { get; set; }
    public string? ImproveText { get; set; }
    public bool? WouldRecommend { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsSeen { get; set; }

    /// null للتقييم المجهول
    public ReviewerDto? Student { get; set; }
}

public class ReviewSummaryDto
{
    public int Count { get; set; }
    public double? AverageRating { get; set; }
    public double? AvgContent { get; set; }
    public double? AvgExplanation { get; set; }
    public decimal? RecommendPercent { get; set; }
    public Dictionary<int, int> Distribution { get; set; } = new();
    public List<MonthlyTrendDto> MonthlyTrend { get; set; } = new();
    public List<CourseRatingDto> PerCourse { get; set; } = new();
}

public class MonthlyTrendDto
{
    public string Month { get; set; } = null!;
    public int Count { get; set; }
    public double Average { get; set; }
}

public class CourseRatingDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = null!;
    public int Count { get; set; }
    public double Average { get; set; }
}