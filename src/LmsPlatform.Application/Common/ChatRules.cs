namespace LmsPlatform.Application.Common;

public static class ChatRules
{
    public const int MaxContentLength = 4000;
    public const int PreviewLength = 200;

    /// معاينة آخر رسالة للقائمة: تُدمج المسافات وتُقصّ، ولو مرفق فقط يظهر اسمه
    public static string Preview(string? content, string? attachmentName)
    {
        var text = string.Join(' ',
            (content ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        if (text.Length == 0)
        {
            if (string.IsNullOrWhiteSpace(attachmentName)) return string.Empty;
            var label = $"مرفق: {attachmentName}";
            return label.Length <= PreviewLength ? label : label[..(PreviewLength - 3)] + "...";
        }

        return text.Length <= PreviewLength ? text : text[..(PreviewLength - 3)] + "...";
    }
}