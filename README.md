# Hifz session tracker API + Angular front end

A small app for a Quran memorisation circle: record each session (surah and ayah range,
with a grade), track how much each student has memorised, and keep a revision queue that
brings every portion back on a spaced schedule.

> **Personal portfolio project.** This is a demo I built to practise and show my work in
> ASP.NET Core and Angular. It is not client work and contains no data from any employer,
> customer or real student.

## Features

- **JWT authentication** with two roles: `Teacher` (records sessions, completes revisions)
  and `Student` (sees only their own revision queue).
- **Sessions** store the surah, ayah range, the grade (`Excellent`, `Good`, `Repeat`) and the
  computed ayah count, and are rejected when the range is invalid.
- **Spaced revision** — a newly memorised portion comes back after 1 day; a good recitation
  keeps it on the same step, an excellent one moves it up the ladder (1 → 3 → 7 → 14 → 30
  days), and a repeat sends it back to 1 day. Completing a revision closes it and schedules
  the next one.
- **Progress per student** — sessions, total ayat memorised, open revisions, last session.
- **Angular front end** — login, students page with progress and the teacher's forms
  (add student, record session), and a revision queue where each portion can be graded.

## Stack

| Layer | Technology |
| --- | --- |
| API | ASP.NET Core 8 Web API, C# |
| Data | EF Core 8 with SQLite |
| Auth | JWT bearer tokens, `PasswordHasher<T>` |
| Tests | xUnit (revision ladder, scheduling, progress) |
| Front end | Angular 18 (standalone components, signals, reactive forms) |
| Docs | Swagger / OpenAPI |

## Layout

```
backend/
  src/Hifz.Api/          Web API: controllers, EF Core context, HifzService, RevisionScheduler
  tests/Hifz.Tests/      xUnit tests for the revision rules
frontend/                Angular application
```

## Running it

### 1. API

```bash
cd backend/src/Hifz.Api
dotnet restore
dotnet run --urls http://localhost:5082
```

The SQLite database (`hifz.db`) is created and seeded on first run with two students and a
couple of sessions/revisions.
Swagger UI: <http://localhost:5082/swagger>

| Username | Password | Role |
| --- | --- | --- |
| `teacher` | `teacher123` | Teacher |
| `yusuf` | `yusuf1234` | Student (linked to the student "Yusuf Ibrahim") |

### 2. Front end

```bash
cd frontend
npm install
npm start
```

Runs at <http://localhost:4200> and calls the API at `http://localhost:5082`
(see `src/app/core/config.ts`).

### 3. Tests

```bash
cd backend
dotnet test tests/Hifz.Tests/Hifz.Tests.csproj
```

## API

| Method | Route | Notes |
| --- | --- | --- |
| `POST` | `/api/auth/login` | Returns a JWT, role and the linked student id |
| `GET` | `/api/students` | Every active student with progress |
| `POST` | `/api/students` | Teacher only |
| `GET` | `/api/students/{id}/progress` | One student's progress |
| `POST` | `/api/sessions` | Teacher only: records a session and schedules the first revision |
| `GET` | `/api/revisions/due?date=` | Due revisions; students only see their own |
| `POST` | `/api/revisions/{id}/complete` | Teacher only: `{ "grade": "Excellent" }` |

## Design notes

- **The ladder is one small class** (`RevisionScheduler`) with the intervals in an array, so
  the schedule can be tuned or replaced without touching the service or the controllers. It
  is the part of the domain worth testing, and it is tested directly.
- **Completing a revision never edits the old row** — the completed item is kept as history
  and a new item is created for the next step, which keeps the audit trail intact.
- **Student scoping happens in the query**, not after it, so a student cannot see another
  student's queue even if the id is guessed.
- **Ayah counts are stored** rather than recomputed, because a session is a historical fact
  and progress totals should not shift if the rules around ranges change later.

## License

MIT — see [LICENSE](LICENSE).
