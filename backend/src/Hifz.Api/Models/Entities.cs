namespace Hifz.Api.Models;

public static class Roles
{
    public const string Teacher = "Teacher";
    public const string Student = "Student";
}

public static class Grades
{
    public const string Excellent = "Excellent";
    public const string Good = "Good";
    public const string Repeat = "Repeat";

    public static readonly string[] All = { Excellent, Good, Repeat };
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.Teacher;

    /// <summary>Set when the account belongs to a student.</summary>
    public int? StudentId { get; set; }
    public Student? Student { get; set; }
}

public class Student
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? GuardianName { get; set; }
    public string Level { get; set; } = "Beginner";
    public DateOnly JoinedOn { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public bool IsActive { get; set; } = true;
}

public class MemorizationSession
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public DateOnly SessionDate { get; set; }
    public string SurahName { get; set; } = string.Empty;
    public int FromAyah { get; set; }
    public int ToAyah { get; set; }

    /// <summary>Ayat covered by this session (ToAyah - FromAyah + 1).</summary>
    public int AyahCount { get; set; }

    /// <summary>Excellent, Good or Repeat.</summary>
    public string Grade { get; set; } = Grades.Good;

    public string? Notes { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RevisionItem
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public string SurahName { get; set; } = string.Empty;
    public int FromAyah { get; set; }
    public int ToAyah { get; set; }

    public DateOnly DueOn { get; set; }

    /// <summary>Position in the revision ladder (0 = one day, then 3, 7, 14, 30).</summary>
    public int Stage { get; set; }

    public string? LastGrade { get; set; }
    public bool IsDone { get; set; }
    public int SourceSessionId { get; set; }
}
