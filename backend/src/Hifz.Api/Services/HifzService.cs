using Hifz.Api.Data;
using Hifz.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hifz.Api.Services;

public class HifzRuleException : Exception
{
    public int StatusCode { get; }

    public HifzRuleException(string message, int statusCode = 400) : base(message) => StatusCode = statusCode;
}

public record SessionInput(int StudentId, DateOnly SessionDate, string SurahName, int FromAyah, int ToAyah, string Grade, string? Notes);

public class HifzService
{
    private readonly AppDbContext _db;
    private readonly RevisionScheduler _scheduler;

    public HifzService(AppDbContext db, RevisionScheduler? scheduler = null)
    {
        _db = db;
        _scheduler = scheduler ?? new RevisionScheduler();
    }

    public async Task<(MemorizationSession Session, RevisionItem Revision)> RecordSessionAsync(SessionInput input, string recordedBy)
    {
        if (!Grades.All.Contains(input.Grade))
        {
            throw new HifzRuleException($"Unknown grade '{input.Grade}'. Use Excellent, Good or Repeat.");
        }

        if (input.FromAyah < 1 || input.ToAyah < input.FromAyah)
        {
            throw new HifzRuleException("Ayah range is invalid: ToAyah must be at least FromAyah, and both at least 1.");
        }

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == input.StudentId)
            ?? throw new HifzRuleException("Unknown student.", 404);

        var session = new MemorizationSession
        {
            StudentId = student.Id,
            SessionDate = input.SessionDate,
            SurahName = input.SurahName.Trim(),
            FromAyah = input.FromAyah,
            ToAyah = input.ToAyah,
            AyahCount = input.ToAyah - input.FromAyah + 1,
            Grade = input.Grade,
            Notes = input.Notes,
            RecordedBy = recordedBy,
        };

        var (dueOn, stage) = _scheduler.FirstRevision(input.SessionDate);

        var revision = new RevisionItem
        {
            StudentId = student.Id,
            SurahName = session.SurahName,
            FromAyah = session.FromAyah,
            ToAyah = session.ToAyah,
            DueOn = dueOn,
            Stage = stage,
            LastGrade = input.Grade,
        };

        _db.Sessions.Add(session);
        _db.Revisions.Add(revision);
        await _db.SaveChangesAsync();

        return (session, revision);
    }

    public async Task<(RevisionItem Completed, RevisionItem Next)> CompleteRevisionAsync(
        int revisionId, string grade, DateOnly completedOn)
    {
        if (!Grades.All.Contains(grade))
        {
            throw new HifzRuleException($"Unknown grade '{grade}'. Use Excellent, Good or Repeat.");
        }

        var revision = await _db.Revisions.FirstOrDefaultAsync(r => r.Id == revisionId)
            ?? throw new HifzRuleException("Unknown revision.", 404);

        if (revision.IsDone)
        {
            throw new HifzRuleException("This revision is already completed.", 409);
        }

        revision.IsDone = true;
        revision.LastGrade = grade;

        var (dueOn, stage) = _scheduler.Next(completedOn, revision.Stage, grade);

        var next = new RevisionItem
        {
            StudentId = revision.StudentId,
            SurahName = revision.SurahName,
            FromAyah = revision.FromAyah,
            ToAyah = revision.ToAyah,
            DueOn = dueOn,
            Stage = stage,
            LastGrade = grade,
            SourceSessionId = revision.SourceSessionId,
        };

        _db.Revisions.Add(next);
        await _db.SaveChangesAsync();

        return (revision, next);
    }

    public async Task<StudentProgress> GetProgressAsync(int studentId)
    {
        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == studentId)
            ?? throw new HifzRuleException("Unknown student.", 404);

        var sessions = await _db.Sessions.AsNoTracking()
            .Where(s => s.StudentId == studentId)
            .ToListAsync();

        var totalAyat = sessions.Sum(s => s.AyahCount);
        var lastSession = sessions.OrderByDescending(s => s.SessionDate).FirstOrDefault();

        var openRevisions = await _db.Revisions.AsNoTracking()
            .CountAsync(r => r.StudentId == studentId && !r.IsDone);

        return new StudentProgress(
            student.Id,
            student.FullName,
            student.Level,
            sessions.Count,
            totalAyat,
            openRevisions,
            lastSession?.SessionDate,
            lastSession?.SurahName);
    }
}

public record StudentProgress(
    int StudentId,
    string FullName,
    string Level,
    int SessionCount,
    int TotalAyatMemorised,
    int OpenRevisions,
    DateOnly? LastSessionDate,
    string? LastSurah);
