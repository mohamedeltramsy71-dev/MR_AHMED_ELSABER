namespace LmsPlatform.Domain.Entities;

public class Level
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<User> Students { get; set; } = new List<User>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}