using Hifz.Api.Data;
using Hifz.Api.Models;
using Hifz.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hifz.Tests;

public class HifzServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly HifzService _hifz;
    private readonly RevisionScheduler _scheduler = new();
    private readonly Student _student;

    public HifzServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _student = new Student { FullName = "Yusuf", Level = "Beginner" };
        _db.Students.Add(_student);
        _db.SaveChanges();

        _hifz = new HifzService(_db, _scheduler);
    }

    [Fact]
    public void Ladder_advances_on_excellent_and_holds_on_good()
    {
        var start = new DateOnly(2027, 1, 1);

        var excellent = _scheduler.Next(start, 0, Grades.Excellent);
        Assert.Equal(1, excellent.Stage);
        Assert.Equal(start.AddDays(3), excellent.DueOn);

        var good = _scheduler.Next(start, 1, Grades.Good);
        Assert.Equal(1, good.Stage);
        Assert.Equal(start.AddDays(3), good.DueOn);
    }

    [Fact]
    public void Ladder_resets_to_one_day_on_repeat_and_caps_at_thirty_days()
    {
        var start = new DateOnly(2027, 1, 1);

        var repeat = _scheduler.Next(start, 3, Grades.Repeat);
        Assert.Equal(0, repeat.Stage);
        Assert.Equal(start.AddDays(1), repeat.DueOn);

        var capped = _scheduler.Next(start, 4, Grades.Excellent);
        Assert.Equal(4, capped.Stage);
        Assert.Equal(start.AddDays(30), capped.DueOn);
    }

    [Fact]
    public async Task Recording_a_session_creates_a_revision_due_the_next_day()
    {
        var date = new DateOnly(2027, 2, 1);

        var (session, revision) = await _hifz.RecordSessionAsync(
            new SessionInput(_student.Id, date, "Al-Fatihah", 1, 7, Grades.Good, "Good flow"), "teacher");

        Assert.Equal(7, session.AyahCount);
        Assert.Equal(date.AddDays(1), revision.DueOn);
        Assert.Equal(0, revision.Stage);
        Assert.False(revision.IsDone);
    }

    [Fact]
    public async Task Recording_rejects_an_invalid_ayah_range()
    {
        var ex = await Assert.ThrowsAsync<HifzRuleException>(() => _hifz.RecordSessionAsync(
            new SessionInput(_student.Id, new DateOnly(2027, 2, 1), "Al-Fatihah", 5, 3, Grades.Good, null), "teacher"));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Completing_a_revision_schedules_the_next_step()
    {
        var (_, revision) = await _hifz.RecordSessionAsync(
            new SessionInput(_student.Id, new DateOnly(2027, 3, 1), "Al-Ikhlas", 1, 4, Grades.Good, null), "teacher");

        var completedOn = new DateOnly(2027, 3, 2);
        var (completed, next) = await _hifz.CompleteRevisionAsync(revision.Id, Grades.Excellent, completedOn);

        Assert.True(completed.IsDone);
        Assert.Equal(Grades.Excellent, completed.LastGrade);
        Assert.Equal(1, next.Stage);
        Assert.Equal(completedOn.AddDays(3), next.DueOn);
    }

    [Fact]
    public async Task Completing_the_same_revision_twice_is_rejected()
    {
        var (_, revision) = await _hifz.RecordSessionAsync(
            new SessionInput(_student.Id, new DateOnly(2027, 4, 1), "Al-Kawthar", 1, 3, Grades.Good, null), "teacher");

        await _hifz.CompleteRevisionAsync(revision.Id, Grades.Good, new DateOnly(2027, 4, 2));

        var ex = await Assert.ThrowsAsync<HifzRuleException>(() =>
            _hifz.CompleteRevisionAsync(revision.Id, Grades.Good, new DateOnly(2027, 4, 3)));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Progress_sums_the_ayat_and_counts_open_revisions()
    {
        await _hifz.RecordSessionAsync(
            new SessionInput(_student.Id, new DateOnly(2027, 5, 1), "Al-Fatihah", 1, 7, Grades.Good, null), "teacher");
        await _hifz.RecordSessionAsync(
            new SessionInput(_student.Id, new DateOnly(2027, 5, 3), "Al-Ikhlas", 1, 4, Grades.Excellent, null), "teacher");

        var progress = await _hifz.GetProgressAsync(_student.Id);

        Assert.Equal(2, progress.SessionCount);
        Assert.Equal(11, progress.TotalAyatMemorised);
        Assert.Equal(2, progress.OpenRevisions);
        Assert.Equal("Al-Ikhlas", progress.LastSurah);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
