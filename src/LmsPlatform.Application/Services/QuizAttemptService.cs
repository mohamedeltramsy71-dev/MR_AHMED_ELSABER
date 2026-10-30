using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

internal sealed record QuizInfo(int Id, int CourseId, string Title, string? Description,
    byte PassingPercent, int? TimeLimitMinutes, int? MaxAttempts, bool ShuffleQuestions);

public class QuizAttemptService : IQuizAttemptService
{
    // مهلة سماح لتأخّر الشبكة عند التسليم التلقائي من الواجهة
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(30);

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly IProgressService _progress;

    public QuizAttemptService(IAppDbContext db, ICurrentUser current,
        IDateTimeProvider clock, IProgressService progress)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _progress = progress;
    }

    public async Task<StudentQuizDto> GetForStudentAsync(int quizId, CancellationToken ct = default)
    {
        var (quiz, _) = await LoadAsync(quizId, ct);
        var sid = _current.UserId;

        await FinalizeExpiredAsync(quiz, sid, _clock.UtcNow, ct);

        var attempts = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.QuizId == quiz.Id && a.StudentId == sid)
            .Select(a => new { a.Id, a.StartedAt, a.SubmittedAt, a.Percent, a.IsPassed })
            .ToListAsync(ct);

        var open = attempts.FirstOrDefault(a => a.SubmittedAt == null);
        var best = attempts.Where(a => a.SubmittedAt != null && a.Percent != null).Max(a => a.Percent);

        var questionsCount = await _db.Questions.CountAsync(q => q.QuizId == quiz.Id, ct);
        var totalPoints = await _db.Questions.Where(q => q.QuizId == quiz.Id)
            .SumAsync(q => (decimal?)q.Points, ct) ?? 0;

        return new StudentQuizDto
        {
            Id = quiz.Id,
            CourseId = quiz.CourseId,
            Title = quiz.Title,
            Description = quiz.Description,
            PassingPercent = quiz.PassingPercent,
            TimeLimitMinutes = quiz.TimeLimitMinutes,
            MaxAttempts = quiz.MaxAttempts,
            AttemptsUsed = attempts.Count,
            AttemptsLeft = quiz.MaxAttempts is null ? null : Math.Max(0, quiz.MaxAttempts.Value - attempts.Count),
            QuestionsCount = questionsCount,
            TotalPoints = totalPoints,
            BestPercent = best,
            IsPassed = attempts.Any(a => a.IsPassed == true),
            OpenAttemptId = open?.Id,
            OpenAttemptEndsAt = open is null ? null : EndsAt(quiz, open.StartedAt)
        };
    }

    public async Task<StartAttemptResponse> StartAsync(int quizId, CancellationToken ct = default)
    {
        var (quiz, _) = await LoadAsync(quizId, ct);
        var sid = _current.UserId;
        var now = _clock.UtcNow;

        await FinalizeExpiredAsync(quiz, sid, now, ct);

        // محاولة مفتوحة موجودة: نرجّعها بدل ما نحرق محاولة جديدة
        var attempt = await _db.QuizAttempts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.QuizId == quiz.Id && a.StudentId == sid && a.SubmittedAt == null, ct);

        if (attempt is null)
        {
            var numbers = await _db.QuizAttempts.AsNoTracking()
                .Where(a => a.QuizId == quiz.Id && a.StudentId == sid)
                .Select(a => a.AttemptNumber)
                .ToListAsync(ct);

            if (quiz.MaxAttempts.HasValue && numbers.Count >= quiz.MaxAttempts.Value)
                throw new ConflictException(ErrorCodes.AttemptsExceeded, "تجاوزت عدد المحاولات المسموح");

            var total = await _db.Questions.Where(q => q.QuizId == quiz.Id)
                .SumAsync(q => (decimal?)q.Points, ct) ?? 0;

            if (total <= 0)
                throw new ValidationFailedException("quiz", "الاختبار لا يحتوي على أسئلة");

            attempt = new QuizAttempt
            {
                QuizId = quiz.Id,
                StudentId = sid,
                AttemptNumber = (numbers.Count == 0 ? 0 : numbers.Max()) + 1,
                StartedAt = now,
                TotalPoints = total
            };

            _db.QuizAttempts.Add(attempt);
            await _db.SaveChangesAsync(ct);
        }

        return await BuildStartAsync(quiz, attempt, ct);
    }

    public async Task<AttemptResultDto> SubmitAsync(int attemptId, SubmitAttemptRequest request, CancellationToken ct = default)
    {
        var sid = _current.UserId;
        var now = _clock.UtcNow;

        var attempt = await _db.QuizAttempts.Include(a => a.Quiz)
            .FirstOrDefaultAsync(a => a.Id == attemptId, ct)
            ?? throw new NotFoundException("المحاولة غير موجودة");

        // الطالب لا يلمس محاولة غيره
        if (attempt.StudentId != sid) throw new ForbiddenException();

        if (attempt.SubmittedAt != null)
            throw new ConflictException(ErrorCodes.AttemptAlreadySubmitted, "تم تسليم هذه المحاولة من قبل");

        var enrollmentId = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == sid && e.CourseId == attempt.Quiz.CourseId)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync(ct)
            ?? throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");

        var limit = attempt.Quiz.TimeLimitMinutes;
        var late = limit.HasValue && now > attempt.StartedAt.AddMinutes(limit.Value) + Grace;

        var questions = await _db.Questions.AsNoTracking()
            .Where(q => q.QuizId == attempt.QuizId)
            .Select(q => new
            {
                q.Id,
                q.Points,
                Options = q.Options.Select(o => new { o.Id, o.IsCorrect }).ToList()
            })
            .ToListAsync(ct);

        var optionsByQuestion = questions.ToDictionary(q => q.Id, q => q.Options.Select(o => o.Id).ToHashSet());

        // بعد انتهاء الوقت والمهلة: تُقفل المحاولة بدون احتساب إجاباتها
        var answers = late
            ? new Dictionary<int, HashSet<int>>()
            : ParseAnswers(request, optionsByQuestion);

        var keys = questions
            .Select(q => new QuestionKey(q.Id, q.Points, q.Options.Where(o => o.IsCorrect).Select(o => o.Id).ToHashSet()))
            .ToList();

        var grade = QuizGrader.Grade(keys,
            answers.ToDictionary(kv => kv.Key, kv => (IReadOnlySet<int>)kv.Value),
            attempt.Quiz.PassingPercent);

        attempt.Score = grade.Score;
        attempt.TotalPoints = grade.TotalPoints;
        attempt.Percent = grade.Percent;
        attempt.IsPassed = grade.IsPassed;
        attempt.SubmittedAt = late ? attempt.StartedAt.AddMinutes(limit!.Value) : now;

        foreach (var (questionId, selected) in answers)
            foreach (var optionId in selected)
                _db.AttemptAnswers.Add(new AttemptAnswer
                {
                    AttemptId = attempt.Id,
                    QuestionId = questionId,
                    OptionId = optionId
                });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // تسليم متزامن لنفس المحاولة: الفهرس الفريد يمنع تكرار الإجابات
            throw new ConflictException(ErrorCodes.AttemptAlreadySubmitted, "تم تسليم هذه المحاولة من قبل");
        }

        if (grade.IsPassed)
            await _progress.EvaluateCompletionAsync(enrollmentId, ct);

        return await BuildResultAsync(attempt.Id, ct);
    }

    public async Task<AttemptResultDto> GetResultAsync(int attemptId, CancellationToken ct = default)
    {
        var owner = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.Id == attemptId)
            .Select(a => new { a.StudentId, a.SubmittedAt })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("المحاولة غير موجودة");

        if (owner.StudentId != _current.UserId) throw new ForbiddenException();

        if (owner.SubmittedAt is null)
            throw new AppException("ATTEMPT_NOT_SUBMITTED", "المحاولة لم تُسلَّم بعد", 409);

        return await BuildResultAsync(attemptId, ct);
    }

    // ---------- Helpers ----------

    private async Task<(QuizInfo Quiz, int EnrollmentId)> LoadAsync(int quizId, CancellationToken ct)
    {
        // غير المنشور (الاختبار أو الكورس) لا يظهر للطلاب مطلقًا
        var quiz = await _db.Quizzes.AsNoTracking()
            .Where(q => q.Id == quizId && q.IsPublished && q.Course.IsPublished)
            .Select(q => new QuizInfo(q.Id, q.CourseId, q.Title, q.Description, q.PassingPercent,
                q.TimeLimitMinutes, q.MaxAttempts, q.ShuffleQuestions))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الاختبار غير موجود");

        var enrollmentId = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == _current.UserId && e.CourseId == quiz.CourseId)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync(ct);

        if (enrollmentId is null)
            throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");

        return (quiz, enrollmentId.Value);
    }

    /// المحاولات المنسية التي انتهى وقتها (والمهلة) تُقفل بصفر
    private async Task FinalizeExpiredAsync(QuizInfo quiz, int studentId, DateTime now, CancellationToken ct)
    {
        if (quiz.TimeLimitMinutes is null) return;

        var limit = TimeSpan.FromMinutes(quiz.TimeLimitMinutes.Value);

        var open = await _db.QuizAttempts
            .Where(a => a.QuizId == quiz.Id && a.StudentId == studentId && a.SubmittedAt == null)
            .ToListAsync(ct);

        var changed = false;
        foreach (var a in open.Where(a => now > a.StartedAt + limit + Grace))
        {
            a.SubmittedAt = a.StartedAt + limit;
            a.Score = 0;
            a.Percent = 0;
            a.IsPassed = false;
            changed = true;
        }

        if (changed) await _db.SaveChangesAsync(ct);
    }

    private async Task<StartAttemptResponse> BuildStartAsync(QuizInfo quiz, QuizAttempt attempt, CancellationToken ct)
    {
        var questions = await _db.Questions.AsNoTracking()
            .Where(q => q.QuizId == quiz.Id)
            .OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
            .Select(q => new StudentQuestionDto
            {
                Id = q.Id,
                Text = q.Text,
                QuestionType = q.QuestionType,
                Points = q.Points,
                ImageUrl = q.ImageUrl,
                Options = q.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id)
                    .Select(o => new StudentOptionDto { Id = o.Id, Text = o.Text })
                    .ToList()
            })
            .ToListAsync(ct);

        // ترتيب عشوائي ثابت لنفس المحاولة (عند الاستكمال يرجع نفس الترتيب)
        if (quiz.ShuffleQuestions)
        {
            var rnd = new Random(attempt.Id);
            questions = questions.OrderBy(_ => rnd.Next()).ToList();
        }

        return new StartAttemptResponse
        {
            AttemptId = attempt.Id,
            QuizId = quiz.Id,
            Title = quiz.Title,
            StartedAt = attempt.StartedAt,
            EndsAt = EndsAt(quiz, attempt.StartedAt),
            TimeLimitMinutes = quiz.TimeLimitMinutes,
            Questions = questions
        };
    }

    private static DateTime? EndsAt(QuizInfo quiz, DateTime startedAt)
        => quiz.TimeLimitMinutes is null ? null : startedAt.AddMinutes(quiz.TimeLimitMinutes.Value);

    private static Dictionary<int, HashSet<int>> ParseAnswers(
        SubmitAttemptRequest request, Dictionary<int, HashSet<int>> optionsByQuestion)
    {
        var result = new Dictionary<int, HashSet<int>>();

        foreach (var a in request.Answers)
        {
            if (!optionsByQuestion.TryGetValue(a.QuestionId, out var valid))
                throw new ValidationFailedException("answers", "يوجد سؤال لا يتبع هذا الاختبار");

            if (result.ContainsKey(a.QuestionId))
                throw new ValidationFailedException("answers", "يوجد سؤال مكرر في الإجابات");

            var selected = a.OptionIds.Distinct().ToHashSet();
            if (selected.Any(id => !valid.Contains(id)))
                throw new ValidationFailedException("answers", "يوجد اختيار لا يتبع السؤال");

            result[a.QuestionId] = selected;
        }

        return result;
    }

    private async Task<AttemptResultDto> BuildResultAsync(int attemptId, CancellationToken ct)
    {
        var a = await _db.QuizAttempts.AsNoTracking()
            .Where(x => x.Id == attemptId)
            .Select(x => new
            {
                x.Id,
                x.QuizId,
                x.AttemptNumber,
                x.Score,
                x.TotalPoints,
                x.Percent,
                x.IsPassed,
                x.SubmittedAt,
                QuizTitle = x.Quiz.Title,
                x.Quiz.PassingPercent,
                x.Quiz.ShowCorrectAnswers,
                x.Quiz.CourseId
            })
            .FirstAsync(ct);

        var enrollment = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == _current.UserId && e.CourseId == a.CourseId)
            .Select(e => new { e.Id, Completed = e.CompletedAt != null })
            .FirstOrDefaultAsync(ct);

        var dto = new AttemptResultDto
        {
            AttemptId = a.Id,
            QuizId = a.QuizId,
            QuizTitle = a.QuizTitle,
            AttemptNumber = a.AttemptNumber,
            Score = a.Score,
            TotalPoints = a.TotalPoints,
            Percent = a.Percent,
            IsPassed = a.IsPassed,
            PassingPercent = a.PassingPercent,
            SubmittedAt = a.SubmittedAt,
            CourseCompleted = enrollment?.Completed ?? false,
            CertificateAvailable = enrollment != null
                && await _db.Certificates.AsNoTracking().AnyAsync(c => c.EnrollmentId == enrollment.Id, ct)
        };

        if (!a.ShowCorrectAnswers) return dto;

        var selectedByQuestion = (await _db.AttemptAnswers.AsNoTracking()
                .Where(x => x.AttemptId == attemptId)
                .Select(x => new { x.QuestionId, x.OptionId })
                .ToListAsync(ct))
            .GroupBy(x => x.QuestionId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.OptionId).ToHashSet());

        var questions = await _db.Questions.AsNoTracking()
            .Where(q => q.QuizId == a.QuizId)
            .OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
            .Select(q => new
            {
                q.Id,
                q.Text,
                q.Points,
                q.Explanation,
                Options = q.Options.OrderBy(o => o.SortOrder).ThenBy(o => o.Id)
                    .Select(o => new { o.Id, o.Text, o.IsCorrect }).ToList()
            })
            .ToListAsync(ct);

        dto.Review = questions.Select(q =>
        {
            selectedByQuestion.TryGetValue(q.Id, out var selected);
            selected ??= new HashSet<int>();

            var correctIds = q.Options.Where(o => o.IsCorrect).Select(o => o.Id).ToHashSet();
            var ok = correctIds.Count > 0 && selected.SetEquals(correctIds);

            return new ReviewQuestionDto
            {
                QuestionId = q.Id,
                Text = q.Text,
                Points = q.Points,
                EarnedPoints = ok ? q.Points : 0,
                IsCorrect = ok,
                Explanation = q.Explanation,
                Options = q.Options.Select(o => new ReviewOptionDto
                {
                    Id = o.Id,
                    Text = o.Text,
                    IsCorrect = o.IsCorrect,
                    WasSelected = selected.Contains(o.Id)
                }).ToList()
            };
        }).ToList();

        return dto;
    }
}