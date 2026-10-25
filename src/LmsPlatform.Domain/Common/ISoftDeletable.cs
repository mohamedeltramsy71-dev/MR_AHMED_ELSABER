namespace LmsPlatform.Domain.Common;

public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
}