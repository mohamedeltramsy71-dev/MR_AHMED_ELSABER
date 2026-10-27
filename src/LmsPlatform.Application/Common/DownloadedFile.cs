namespace LmsPlatform.Application.Common;

public record DownloadedFile(Stream Stream, string ContentType, string FileName);