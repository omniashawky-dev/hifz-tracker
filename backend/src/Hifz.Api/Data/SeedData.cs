using Hifz.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Hifz.Api.Data;

public static class SeedData
{
    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.Users.Any())
        {
            return;
        }

        var hasher = new PasswordHasher<User>();

        var students = new List<Student>
        {
            new() { FullName = "Yusuf Ibrahim", GuardianName = "Ibrahim", Level = "Beginner" },
            new() { FullName = "Sara Ibrahim", GuardianName = "Ibrahim", Level = "Intermediate" },
        };
        db.Students.AddRange(students);
        db.SaveChanges();

        var teacher = new User
        {
            Username = "teacher",
            FullName = "Ustadh Ahmed",
            Role = Roles.Teacher,
        };
        teacher.PasswordHash = hasher.HashPassword(teacher, "teacher123");

        var studentUser = new User
        {
            Username = "yusuf",
            FullName = "Yusuf Ibrahim",
            Role = Roles.Student,
            StudentId = students[0].Id,
        };
        studentUser.PasswordHash = hasher.HashPassword(studentUser, "yusuf1234");

        db.Users.AddRange(teacher, studentUser);
        db.SaveChanges();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var firstSession = new MemorizationSession
        {
            StudentId = students[0].Id,
            SessionDate = today.AddDays(-2),
            SurahName = "Al-Fatihah",
            FromAyah = 1,
            ToAyah = 7,
            AyahCount = 7,
            Grade = Grades.Good,
            RecordedBy = "teacher",
        };

        var secondSession = new MemorizationSession
        {
            StudentId = students[1].Id,
            SessionDate = today.AddDays(-1),
            SurahName = "Al-Ikhlas",
            FromAyah = 1,
            ToAyah = 4,
            AyahCount = 4,
            Grade = Grades.Excellent,
            RecordedBy = "teacher",
        };

        db.Sessions.AddRange(firstSession, secondSession);
        db.SaveChanges();

        db.Revisions.AddRange(
            new RevisionItem
            {
                StudentId = students[0].Id,
                SurahName = "Al-Fatihah",
                FromAyah = 1,
                ToAyah = 7,
                DueOn = today,
                Stage = 1,
                LastGrade = Grades.Good,
                SourceSessionId = firstSession.Id,
            },
            new RevisionItem
            {
                StudentId = students[1].Id,
                SurahName = "Al-Ikhlas",
                FromAyah = 1,
                ToAyah = 4,
                DueOn = today.AddDays(3),
                Stage = 1,
                LastGrade = Grades.Excellent,
                SourceSessionId = secondSession.Id,
            });

        db.SaveChanges();
    }
}
