namespace LmsPlatform.Application.DTOs.Levels;

public class UpsertLevelRequest
{
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}