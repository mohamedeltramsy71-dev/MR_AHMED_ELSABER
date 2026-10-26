using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Common;

public static class ReorderRules
{
    public static void Validate(IReadOnlyList<ReorderItem>? items)
    {
        if (items is null || items.Count == 0)
            throw new ValidationFailedException("items", "قائمة الترتيب فارغة");

        if (items.Count > 500)
            throw new ValidationFailedException("items", "عدد العناصر أكبر من المسموح");

        if (items.Select(i => i.Id).Distinct().Count() != items.Count)
            throw new ValidationFailedException("items", "يوجد عنصر مكرر");

        if (items.Any(i => i.SortOrder < 0))
            throw new ValidationFailedException("items", "الترتيب لا يقل عن صفر");
    }
}