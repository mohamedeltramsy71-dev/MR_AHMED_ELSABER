using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.DTOs.Notes;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LmsPlatform.Application.Services;

public class NoteService : INoteService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly IFileStorage _storage;
    private readonly INotificationService _notifications;
    private readonly IEmailQueue _email;
    private readonly IEmailTemplateRenderer _templates;
    private readonly ILogger<NoteService> _logger;

    public NoteService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock, IFileStorage storage,
        INotificationService notifications, IEmailQueue email, IEmailTemplateRenderer templates,
        ILogger<NoteService> logger)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _storage = storage;
        _notifications = notifications;
        _email = email;
        _templates = templates;
        _logger = logger;
    }

    // ---------- الطالب ----------

    public async Task<NoteRequestDto> RequestAsync(CreateNoteRequest r, CancellationToken ct = default)
    {
        var sid = _current.UserId;

        // غير المنشور لا يظهر للطلاب مطلقًا
        var course = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == r.CourseId && c.IsPublished)
            .Select(c => new { c.Id, c.Title, c.TeacherId })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        var enrolled = await _db.Enrollments.AnyAsync(e => e.StudentId == sid && e.CourseId == course.Id, ct);
        if (!enrolled)
            throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");

        if (await _db.NoteRequests.AnyAsync(
                n => n.StudentId == sid && n.CourseId == course.Id && n.Status == NoteStatus.Pending, ct))
            throw PendingConflict();

        var request = new NoteRequest
        {
            StudentId = sid,
            CourseId = course.Id,
            Message = Clean(r.Message),
            Status = NoteStatus.Pending,
            RequestedAt = _clock.UtcNow
        };
        _db.NoteRequests.Add(request);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // سباق: الفهرس المفلتر (UX_NoteRequests_OnePending) يمنع طلبين معلّقين
            _db.NoteRequests.Remove(request);
            throw PendingConflict();
        }

        var studentName = await _db.Users.AsNoTracking()
            .Where(u => u.Id == sid)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct) ?? "طالب";

        var (title, body) = NoteTexts.Requested(studentName, course.Title, request.Message);
        await _notifications.NotifyAsync(course.TeacherId, NotificationType.NoteRequested, title, body,
            relatedEntityType: "NoteRequest", relatedEntityId: request.Id,
            actionUrl: "/teacher/notes",
            sendEmail: true, emailTemplate: "NoteRequested", ct: ct);

        return new NoteRequestDto
        {
            Id = request.Id,
            CourseId = course.Id,
            CourseTitle = course.Title,
            Message = request.Message,
            Status = request.Status,
            RequestedAt = request.RequestedAt
        };
    }

    public async Task<IReadOnlyList<NoteRequestDto>> GetMineAsync(CancellationToken ct = default)
    {
        var sid = _current.UserId;

        var rows = await _db.NoteRequests.AsNoTracking()
            .Where(n => n.StudentId == sid)
            .OrderByDescending(n => n.RequestedAt).ThenByDescending(n => n.Id)
            .Take(200)
            .Select(n => new NoteRequestDto
            {
                Id = n.Id,
                CourseId = n.CourseId,
                CourseTitle = n.Course.Title,
                Message = n.Message,
                Status = n.Status,
                RequestedAt = n.RequestedAt,
                ProcessedAt = n.ProcessedAt,
                TeacherReply = n.TeacherReply,
                Files = n.Files.OrderBy(f => f.Id)
                    .Select(f => new NoteFileDto { Id = f.Id, FileName = f.FileName, SizeBytes = f.SizeBytes })
                    .ToList()
            })
            .ToListAsync(ct);

        foreach (var f in rows.SelectMany(x => x.Files))
            f.DownloadUrl = $"/api/student/notes/files/{f.Id}";

        return rows;
    }

    public async Task<DownloadedFile> GetFileAsync(int fileId, CancellationToken ct = default)
    {
        var f = await _db.NoteRequestFiles.AsNoTracking()
            .Where(x => x.Id == fileId)
            .Select(x => new
            {
                x.FileName,
                x.FilePath,
                x.ContentType,
                x.NoteRequest.StudentId
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الملف غير موجود");

        // الطالب لا يحمّل ملف طلب غيره
        if (f.StudentId != _current.UserId) throw new ForbiddenException();

        var stream = await _storage.OpenReadAsync(f.FilePath, ct);
        return new DownloadedFile(stream, f.ContentType, f.FileName);
    }

    // ---------- المدرس ----------

    public async Task<PagedResult<TeacherNoteDto>> SearchAsync(NoteFilter f, CancellationToken ct = default)
    {
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 100);
        var tid = _current.UserId;

        // الطالب المحذوف حذفًا ناعمًا تظل طلباته ظاهرة، وطلبات الكورس المحذوف تُخفى
        var q = _db.NoteRequests.IgnoreQueryFilters().AsNoTracking()
            .Where(n => n.Course.TeacherId == tid && !n.Course.IsDeleted);

        if (f.Status.HasValue) q = q.Where(n => n.Status == f.Status);
        if (f.CourseId.HasValue) q = q.Where(n => n.CourseId == f.CourseId);
        if (f.StudentId.HasValue) q = q.Where(n => n.StudentId == f.StudentId);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(n => n.RequestedAt).ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new TeacherNoteDto
            {
                Id = n.Id,
                StudentId = n.StudentId,
                StudentName = n.Student.FullName,
                CourseId = n.CourseId,
                CourseTitle = n.Course.Title,
                Message = n.Message,
                Status = n.Status,
                RequestedAt = n.RequestedAt,
                ProcessedAt = n.ProcessedAt,
                TeacherReply = n.TeacherReply,
                FilesCount = n.Files.Count
            })
            .ToListAsync(ct);

        return new PagedResult<TeacherNoteDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<TeacherNoteDetailsDto> GetAsync(int id, CancellationToken ct = default)
    {
        await EnsureTeacherOwnsAsync(id, ct);
        return await DetailsAsync(id, ct);
    }

    public async Task<TeacherNoteDetailsDto> DeliverAsync(int id, IReadOnlyList<NoteUpload> files, string? reply,
        CancellationToken ct = default)
    {
        var replyText = Clean(reply);
        if (replyText is { Length: > NoteRules.MaxTextLength })
            throw new ValidationFailedException("reply", "الرد 1000 حرف كحد أقصى");

        if (files.Count == 0)
            throw new ValidationFailedException("files", "ارفع ملفًا واحدًا على الأقل");

        if (files.Count > NoteRules.MaxFiles)
            throw new ValidationFailedException("files", $"الحد الأقصى {NoteRules.MaxFiles} ملفات");

        var request = await GetOwnedPendingAsync(id, ct);
        var now = _clock.UtcNow;

        var saved = new List<(StoredFile Stored, string Name)>();
        try
        {
            foreach (var f in files)
            {
                var stored = await _storage.SaveAsync(f.Stream, FileKind.NoteFile, f.FileName, f.ContentType, ct);
                saved.Add((stored, CleanFileName(f.FileName)));
            }

            var rows = saved.Select(s => new NoteRequestFile
            {
                NoteRequestId = request.Id,
                FileName = s.Name,
                FilePath = s.Stored.Path,
                ContentType = s.Stored.ContentType,
                SizeBytes = s.Stored.SizeBytes,
                UploadedAt = now
            }).ToList();

            _db.NoteRequestFiles.AddRange(rows);

            request.Status = NoteStatus.Delivered;
            request.ProcessedAt = now;
            request.ProcessedByUserId = _current.UserId;
            request.TeacherReply = replyText;

            await _db.SaveChangesAsync(ct);

            await NotifyDeliveredAsync(request, rows, replyText, ct);
        }
        catch
        {
            // أي فشل قبل الحفظ النهائي: لا نترك ملفات يتيمة على القرص
            if (request.Status != NoteStatus.Delivered || request.Files.Count == 0)
                foreach (var s in saved)
                    await _storage.DeleteAsync(s.Stored.Path, CancellationToken.None);
            throw;
        }

        return await DetailsAsync(id, ct);
    }

    public async Task<TeacherNoteDetailsDto> RejectAsync(int id, string? reply, CancellationToken ct = default)
    {
        var replyText = Clean(reply);
        if (replyText is { Length: > NoteRules.MaxTextLength })
            throw new ValidationFailedException("reply", "الرد 1000 حرف كحد أقصى");

        var request = await GetOwnedPendingAsync(id, ct);

        request.Status = NoteStatus.Rejected;
        request.ProcessedAt = _clock.UtcNow;
        request.ProcessedByUserId = _current.UserId;
        request.TeacherReply = replyText;
        await _db.SaveChangesAsync(ct);

        var (title, body) = NoteTexts.Rejected(request.Course.Title, replyText);
        await _notifications.NotifyAsync(request.StudentId, NotificationType.NoteRejected, title, body,
            relatedEntityType: "NoteRequest", relatedEntityId: request.Id,
            actionUrl: "/student/notes",
            sendEmail: true, emailTemplate: "NoteRejected", ct: ct);

        return await DetailsAsync(id, ct);
    }

    // ---------- Helpers ----------

    // إشعار الطالب بالتسليم (موقع) + إيميل بمرفقات لو الإجمالي أقل من 10 MB
    private async Task NotifyDeliveredAsync(NoteRequest request, List<NoteRequestFile> files, string? reply,
        CancellationToken ct)
    {
        var (title, body) = NoteTexts.Delivered(request.Course.Title, reply);

        await _notifications.NotifyAsync(request.StudentId, NotificationType.NoteDelivered, title, body,
            relatedEntityType: "NoteRequest", relatedEntityId: request.Id,
            actionUrl: "/student/notes",
            sendEmail: false, ct: ct);

        try
        {
            var email = await _db.Users.AsNoTracking()
                .Where(u => u.Id == request.StudentId && u.IsActive)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);

            if (string.IsNullOrWhiteSpace(email)) return;

            var attach = NoteRules.ShouldAttach(files.Sum(f => f.SizeBytes));
            var emailBody = NoteTexts.DeliveredEmailBody(reply, files.Select(f => f.FileName).ToList(), attach);
            var rendered = _templates.Render("NoteDelivered", new EmailModel(title, emailBody, "/student/notes"));

            var attachments = attach
                ? files.Select(f => new EmailAttachmentRef(f.FilePath, f.FileName)).ToList()
                : null;

            await _email.EnqueueAsync(email, rendered.Subject, rendered.Html, attachments, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // فشل الإيميل لا يلغي التسليم
            _logger.LogError(ex, "Failed to queue delivery email for note request {Id}", request.Id);
        }
    }

    private async Task<NoteRequest> GetOwnedPendingAsync(int id, CancellationToken ct)
    {
        var request = await _db.NoteRequests.Include(n => n.Course).Include(n => n.Files)
            .FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new NotFoundException("الطلب غير موجود");

        if (request.Course.TeacherId != _current.UserId) throw new ForbiddenException();

        if (request.Status != NoteStatus.Pending)
            throw new AppException("NOTE_NOT_PENDING", "تمت معالجة هذا الطلب من قبل", 409);

        return request;
    }

    private async Task EnsureTeacherOwnsAsync(int id, CancellationToken ct)
    {
        var ownerId = await _db.NoteRequests.IgnoreQueryFilters().AsNoTracking()
            .Where(n => n.Id == id && !n.Course.IsDeleted)
            .Select(n => (int?)n.Course.TeacherId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الطلب غير موجود");

        if (ownerId != _current.UserId) throw new ForbiddenException();
    }

    private async Task<TeacherNoteDetailsDto> DetailsAsync(int id, CancellationToken ct)
    {
        var dto = await _db.NoteRequests.IgnoreQueryFilters().AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new TeacherNoteDetailsDto
            {
                Id = n.Id,
                StudentId = n.StudentId,
                StudentName = n.Student.FullName,
                CourseId = n.CourseId,
                CourseTitle = n.Course.Title,
                Message = n.Message,
                Status = n.Status,
                RequestedAt = n.RequestedAt,
                ProcessedAt = n.ProcessedAt,
                TeacherReply = n.TeacherReply,
                FilesCount = n.Files.Count
            })
            .FirstAsync(ct);

        dto.Files = await _db.NoteRequestFiles.AsNoTracking()
            .Where(f => f.NoteRequestId == id)
            .OrderBy(f => f.Id)
            .Select(f => new NoteFileDto { Id = f.Id, FileName = f.FileName, SizeBytes = f.SizeBytes })
            .ToListAsync(ct);

        return dto;
    }

    private static ConflictException PendingConflict()
        => new(ErrorCodes.NoteAlreadyPending, "لديك طلب مذكرة معلّق لهذا الكورس بالفعل");

    private static string? Clean(string? text)
    {
        var s = HtmlText.StripTags(text);
        return s.Length == 0 ? null : s;
    }

    private static string CleanFileName(string? name)
    {
        var n = Path.GetFileName(name ?? string.Empty).Trim();
        if (n.Length == 0) return "file";
        return n.Length <= 260 ? n : n[^260..];
    }
}