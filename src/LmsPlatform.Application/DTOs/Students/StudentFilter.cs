namespace LmsPlatform.Application.DTOs.Students;

public class StudentFilter
{
    public string? Search { get; set; }
    public int? LevelId { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}