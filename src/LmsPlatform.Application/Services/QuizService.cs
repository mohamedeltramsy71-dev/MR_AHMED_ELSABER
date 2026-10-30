using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class QuizService : IQuizService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;

    public QuizService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _clock = clock;
    }

    // ---------- Quiz ----------

    public async Task<QuizDto> CreateAsync(int courseId, UpsertQuizRequest r, CancellationToken ct = default)
    {
        await EnsureCourseOwnerAsync(courseId, ct);
        await EnsureSectionBelongsAsync(r.SectionId, courseId, ct);

        var max = await _db.Quizzes.Where(q => q.CourseId == courseId)
            .MaxAsync(q => (int?)q.SortOrder, ct) ?? 0;

        var quiz = new Quiz { CourseId = courseId, SortOrder = max + 1, CreatedAt = _clock.UtcNow };
        Apply(quiz, r);

        _db.Quizzes.Add(quiz);
        await _db.SaveChangesAsync(ct);

        return await GetAsync(quiz.Id, ct);
    }

    public async Task<QuizDto> GetAsync(int id, CancellationToken ct = default)
    {
        await EnsureQuizOwnerAsync(id, ct);

        var dto = await _db.Quizzes.AsNoTracking()
            .Where(q => q.Id == id)
            .Select(q => new QuizDto
            {
                Id = q.Id,
                CourseId = q.CourseId,
                SectionId = q.SectionId,
                Title = q.Title,
                Description = q.Description,
                PassingPercent = q.PassingPercent,
                TimeLimitMinutes = q.TimeLimitMinutes,
                MaxAttempts = q.MaxAttempts,
                ShuffleQuestions = q.ShuffleQuestions,
                ShowCorrectAnswers = q.ShowCorrectAnswers,
                IsRequiredForCertificate = q.IsRequiredForCertificate,
                IsPublished = q.IsPublished,
                SortOrder = q.SortOrder,
                CreatedAt = q.CreatedAt,
                HasAttempts = q.Attempts.Any(),
                Questions = q.Questions.OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                    .Select(x => new QuestionDto
                    {
                        Id = x.Id,
                        Text = x.Text,
                        QuestionType = x.QuestionType,
                        Points = x.Points,
                        ImageUrl = x.ImageUrl,
                        Explanation = x.Explanation,
                        SortOrder = x.SortOrder,
                        Options = x.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id)
                            .Select(o => new OptionDto
                            {
                                Id = o.Id,
                                Text = o.Text,
                                IsCorrect = o.IsCorrect,
                                SortOrder = o.SortOrder
                            }).ToList()
                    }).ToList()
            })
            .FirstAsync(ct);

        dto.TotalPoints = dto.Questions.Sum(x => x.Points);
        return dto;
    }

    public async Task<QuizDto> UpdateAsync(int id, UpsertQuizRequest r, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(id, ct);
        await EnsureSectionBelongsAsync(r.SectionId, quiz.CourseId, ct);

        Apply(quiz, r);
        await _db.SaveChangesAsync(ct);

        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(id, ct);

        if (await _db.QuizAttempts.AnyAsync(a => a.QuizId == id, ct))
            throw new ConflictException(ErrorCodes.QuizHasAttempts,
                "لا يمكن حذف اختبار عليه محاولات، ألغِ نشره بدلًا من حذفه");

        _db.Quizzes.Remove(quiz); // الأسئلة والاختيارات تُحذف بالـ Cascade
        await _db.SaveChangesAsync(ct);
    }

    public async Task PublishAsync(int id, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(id, ct);

        var questions = await _db.Questions.AsNoTracking()
            .Where(q => q.QuizId == id)
            .Select(q => new { q.Id, Correct = q.Options.Count(o => o.IsCorrect) })
            .ToListAsync(ct);

        if (questions.Count == 0)
            throw new ValidationFailedException("quiz", "لا يمكن نشر اختبار بدون سؤال واحد على الأقل");

        if (questions.Any(q => q.Correct == 0))
            throw new ValidationFailedException("quiz", "كل سؤال يجب أن يحتوي على إجابة صحيحة واحدة على الأقل");

        quiz.IsPublished = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task UnpublishAsync(int id, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(id, ct);

        quiz.IsPublished = false;
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Questions ----------

    public async Task<QuestionDto> AddQuestionAsync(int quizId, UpsertQuestionRequest r, CancellationToken ct = default)
    {
        await EnsureQuizOwnerAsync(quizId, ct);

        var max = await _db.Questions.Where(q => q.QuizId == quizId)
            .MaxAsync(q => (int?)q.SortOrder, ct) ?? 0;

        var question = new Question { QuizId = quizId, SortOrder = max + 1 };
        ApplyBasics(question, r);

        var i = 0;
        foreach (var o in r.Options)
        {
            question.Options.Add(new QuestionOption
            {
                Text = o.Text.Trim(),
                IsCorrect = o.IsCorrect,
                SortOrder = ++i
            });
        }

        _db.Questions.Add(question);
        await _db.SaveChangesAsync(ct);

        return ToDto(question);
    }

    public async Task<QuestionDto> UpdateQuestionAsync(int id, UpsertQuestionRequest r, CancellationToken ct = default)
    {
        var question = await GetOwnedQuestionAsync(id, ct);

        var hasAttempts = await _db.QuizAttempts.AnyAsync(a => a.QuizId == question.QuizId, ct);

        if (hasAttempts)
        {
            // بعد وجود محاولات: النصوص فقط (النوع والدرجة والاختيارات والإجابات الصحيحة ثابتة)
            EnsureStructureUnchanged(question, r);

            question.Text = r.Text.Trim();
            question.Explanation = NullIfEmpty(r.Explanation);
            question.ImageUrl = NullIfEmpty(r.ImageUrl);

            foreach (var o in r.Options)
                question.Options.First(e => e.Id == o.Id).Text = o.Text.Trim();
        }
        else
        {
            ApplyBasics(question, r);
            SyncOptions(question, r);
        }

        await _db.SaveChangesAsync(ct);
        return ToDto(question);
    }

    public async Task DeleteQuestionAsync(int id, CancellationToken ct = default)
    {
        var question = await GetOwnedQuestionAsync(id, ct);

        if (await _db.AttemptAnswers.AnyAsync(a => a.QuestionId == id, ct))
            throw new ConflictException(ErrorCodes.QuizHasAttempts,
                "لا يمكن حذف سؤال له إجابات سابقة من الطلاب");

        var remaining = await _db.Questions.CountAsync(q => q.QuizId == question.QuizId && q.Id != id, ct);
        if (remaining == 0 && question.Quiz.IsPublished)
            throw new ValidationFailedException("question", "لا يمكن حذف آخر سؤال في اختبار منشور، ألغِ نشره أولًا");

        _db.Questions.Remove(question); // الاختيارات تُحذف بالـ Cascade
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReorderQuestionsAsync(int quizId, IReadOnlyList<ReorderItem> items, CancellationToken ct = default)
    {
        await EnsureQuizOwnerAsync(quizId, ct);
        ReorderRules.Validate(items);

        var questions = await _db.Questions.Where(q => q.QuizId == quizId).ToDictionaryAsync(q => q.Id, ct);

        foreach (var item in items)
        {
            if (!questions.TryGetValue(item.Id, out var q))
                throw new ValidationFailedException("items", "يوجد سؤال لا يتبع هذا الاختبار");
            q.SortOrder = item.SortOrder;
        }

        await _db.SaveChangesAsync(ct);
    }

    // ---------- Attempts ----------

    public async Task<QuizAttemptsReportDto> GetAttemptsAsync(int quizId, int page, int pageSize, CancellationToken ct = default)
    {
        await EnsureQuizOwnerAsync(quizId, ct);

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = _db.QuizAttempts.AsNoTracking().Where(a => a.QuizId == quizId && a.SubmittedAt != null);

        var attemptsCount = await q.CountAsync(ct);
        var studentsCount = await q.Select(a => a.StudentId).Distinct().CountAsync(ct);
        var passedStudents = await q.Where(a => a.IsPassed == true).Select(a => a.StudentId).Distinct().CountAsync(ct);
        var avg = await q.AverageAsync(a => a.Percent, ct);

        var items = await q
            .OrderByDescending(a => a.SubmittedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new QuizAttemptListItemDto
            {
                AttemptId = a.Id,
                StudentId = a.StudentId,
                StudentName = a.Student.FullName,
                AttemptNumber = a.AttemptNumber,
                Score = a.Score,
                TotalPoints = a.TotalPoints,
                Percent = a.Percent,
                IsPassed = a.IsPassed,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync(ct);

        return new QuizAttemptsReportDto
        {
            Summary = new QuizAttemptsSummaryDto
            {
                AttemptsCount = attemptsCount,
                StudentsCount = studentsCount,
                PassedStudentsCount = passedStudents,
                AveragePercent = avg is null ? null : Math.Round(avg.Value, 2),
                PassRatePercent = studentsCount == 0 ? 0 : Math.Round(passedStudents * 100m / studentsCount, 2)
            },
            Attempts = new PagedResult<QuizAttemptListItemDto>
            {
                Items = items,
                Total = attemptsCount,
                Page = page,
                PageSize = pageSize
            }
        };
    }

    // ---------- Helpers ----------

    private static void Apply(Quiz quiz, UpsertQuizRequest r)
    {
        quiz.Title = r.Title.Trim();
        quiz.Description = NullIfEmpty(r.Description);
        quiz.SectionId = r.SectionId;
        quiz.PassingPercent = (byte)r.PassingPercent;
        quiz.TimeLimitMinutes = r.TimeLimitMinutes;
        quiz.MaxAttempts = r.MaxAttempts;
        quiz.ShuffleQuestions = r.ShuffleQuestions;
        quiz.ShowCorrectAnswers = r.ShowCorrectAnswers;
        quiz.IsRequiredForCertificate = r.IsRequiredForCertificate;
    }

    private static void ApplyBasics(Question q, UpsertQuestionRequest r)
    {
        q.Text = r.Text.Trim();
        q.QuestionType = r.QuestionType;
        q.Points = r.Points;
        q.ImageUrl = NullIfEmpty(r.ImageUrl);
        q.Explanation = NullIfEmpty(r.Explanation);
    }

    private void SyncOptions(Question question, UpsertQuestionRequest r)
    {
        var existing = question.Options.ToDictionary(o => o.Id);
        var incomingIds = r.Options.Where(o => o.Id.HasValue).Select(o => o.Id!.Value).ToList();

        if (incomingIds.Distinct().Count() != incomingIds.Count || incomingIds.Any(i => !existing.ContainsKey(i)))
            throw new ValidationFailedException("options", "يوجد اختيار لا يتبع هذا السؤال");

        foreach (var removed in question.Options.Where(o => !incomingIds.Contains(o.Id)).ToList())
        {
            question.Options.Remove(removed);
            _db.QuestionOptions.Remove(removed);
        }

        var i = 0;
        foreach (var o in r.Options)
        {
            i++;
            if (o.Id.HasValue)
            {
                var e = existing[o.Id.Value];
                e.Text = o.Text.Trim();
                e.IsCorrect = o.IsCorrect;
                e.SortOrder = i;
            }
            else
            {
                question.Options.Add(new QuestionOption
                {
                    QuestionId = question.Id,
                    Text = o.Text.Trim(),
                    IsCorrect = o.IsCorrect,
                    SortOrder = i
                });
            }
        }
    }

    private static void EnsureStructureUnchanged(Question q, UpsertQuestionRequest r)
    {
        var ids = r.Options.Select(o => o.Id).ToList();

        var same = q.QuestionType == r.QuestionType
                   && q.Points == r.Points
                   && r.Options.Count == q.Options.Count
                   && ids.All(i => i.HasValue)
                   && ids.Distinct().Count() == ids.Count
                   && r.Options.All(o => q.Options.Any(e => e.Id == o.Id && e.IsCorrect == o.IsCorrect));

        if (!same)
            throw new ConflictException(ErrorCodes.QuizHasAttempts,
                "لا يمكن تغيير نوع السؤال أو درجته أو اختياراته بعد وجود محاولات، يمكن تعديل النصوص فقط");
    }

    private async Task EnsureCourseOwnerAsync(int courseId, CancellationToken ct)
    {
        var ownerId = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => (int?)c.TeacherId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        if (ownerId != _current.UserId) throw new ForbiddenException();
    }

    private async Task EnsureQuizOwnerAsync(int quizId, CancellationToken ct)
    {
        var ownerId = await _db.Quizzes.AsNoTracking()
            .Where(q => q.Id == quizId)
            .Select(q => (int?)q.Course.TeacherId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الاختبار غير موجود");

        if (ownerId != _current.UserId) throw new ForbiddenException();
    }

    private async Task<Quiz> GetOwnedQuizAsync(int id, CancellationToken ct)
    {
        var quiz = await _db.Quizzes.Include(q => q.Course).FirstOrDefaultAsync(q => q.Id == id, ct)
            ?? throw new NotFoundException("الاختبار غير موجود");

        if (quiz.Course.TeacherId != _current.UserId) throw new ForbiddenException();
        return quiz;
    }

    private async Task<Question> GetOwnedQuestionAsync(int id, CancellationToken ct)
    {
        var question = await _db.Questions
            .Include(q => q.Options)
            .Include(q => q.Quiz).ThenInclude(z => z.Course)
            .FirstOrDefaultAsync(q => q.Id == id, ct)
            ?? throw new NotFoundException("السؤال غير موجود");

        if (question.Quiz.Course.TeacherId != _current.UserId) throw new ForbiddenException();
        return question;
    }

    private async Task EnsureSectionBelongsAsync(int? sectionId, int courseId, CancellationToken ct)
    {
        if (sectionId is null) return;

        var ok = await _db.Sections.AnyAsync(s => s.Id == sectionId && s.CourseId == courseId, ct);
        if (!ok) throw new ValidationFailedException("sectionId", "القسم لا يتبع هذا الكورس");
    }

    private static QuestionDto ToDto(Question q) => new()
    {
        Id = q.Id,
        Text = q.Text,
        QuestionType = q.QuestionType,
        Points = q.Points,
        ImageUrl = q.ImageUrl,
        Explanation = q.Explanation,
        SortOrder = q.SortOrder,
        Options = q.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id)
            .Select(o => new OptionDto { Id = o.Id, Text = o.Text, IsCorrect = o.IsCorrect, SortOrder = o.SortOrder })
            .ToList()
    };

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}