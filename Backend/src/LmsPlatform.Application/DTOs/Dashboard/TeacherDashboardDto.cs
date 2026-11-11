namespace LmsPlatform.Application.DTOs.Dashboard;

public class TeacherDashboardDto
{
    public DashboardTotalsDto Totals { get; set; } = new();
    public List<DailyCountDto> EnrollmentsLast30Days { get; set; } = new();
    public List<LevelCountDto> StudentsPerLevel { get; set; } = new();
    public List<TopCourseDto> TopCourses { get; set; } = new();
    public List<LatestEnrollmentDto> LatestEnrollments { get; set; } = new();
    public List<LatestCertificateDto> LatestCertificates { get; set; } = new();
    public List<LatestReviewDto> LatestReviews { get; set; } = new();
}

public class DashboardTotalsDto
{
    public int Students { get; set; }
    public int Courses { get; set; }
    public int PublishedCourses { get; set; }
    public int Enrollments { get; set; }
    public int CertificatesClaimed { get; set; }
    public int PendingNotes { get; set; }
    public int UnreadMessages { get; set; }
    public int NewReviews { get; set; }
    public double? AverageRating { get; set; }
}

public class DailyCountDto
{
    /// yyyy-MM-dd
    public string Date { get; set; } = null!;
    public int Count { get; set; }
}

public class LevelCountDto
{
    public string LevelName { get; set; } = null!;
    public int Count { get; set; }
}

public class TopCourseDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = null!;
    public int Enrollments { get; set; }
}

public class LatestEnrollmentDto
{
    public string StudentName { get; set; } = null!;
    public string CourseTitle { get; set; } = null!;
    public DateTime At { get; set; }
}

public class LatestCertificateDto
{
    public string StudentName { get; set; } = null!;
    public string CourseTitle { get; set; } = null!;
    public DateTime? ClaimedAt { get; set; }
}

public class LatestReviewDto
{
    public int Id { get; set; }
    public string CourseTitle { get; set; } = null!;
    public int Rating { get; set; }

    /// null للتقييم المجهول
    public string? StudentName { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsSeen { get; set; }
}