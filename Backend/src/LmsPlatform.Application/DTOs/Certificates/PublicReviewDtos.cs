namespace LmsPlatform.Application.DTOs.Reviews;

public class PublicReviewFilter
{
    public int? CourseId { get; set; }
    public int? Rating { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PublicReviewDto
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

    /// الاسم الكامل، أو "طالب" للتقييم المجهول. لا يخرج أي معرّف للطالب.
    public string ReviewerName { get; set; } = null!;
}

public class PublicReviewSummaryDto
{
    /// كل التقييمات (بتعليق وبدونه)
    public int Count { get; set; }

    /// التقييمات التي فيها تعليق (هي اللي تظهر في القائمة)
    public int CommentsCount { get; set; }

    public double? AverageRating { get; set; }
    public double? AvgContent { get; set; }
    public double? AvgExplanation { get; set; }
    public decimal? RecommendPercent { get; set; }
    public Dictionary<int, int> Distribution { get; set; } = new();
}