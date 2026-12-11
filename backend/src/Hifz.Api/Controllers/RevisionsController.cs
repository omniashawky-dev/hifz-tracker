using Hifz.Api.Data;
using Hifz.Api.Models;
using Hifz.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hifz.Api.Controllers;

public record CompleteRevisionRequest(string Grade, DateOnly? CompletedOn);

[ApiController]
[Route("api/revisions")]
[Authorize]
public class RevisionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly HifzService _hifz;

    public RevisionsController(AppDbContext db, HifzService hifz)
    {
        _db = db;
        _hifz = hifz;
    }

    /// <summary>Revisions due on or before the given date (defaults to today).</summary>
    [HttpGet("due")]
    public async Task<ActionResult> Due([FromQuery] DateOnly? date)
    {
        var on = date ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var query = _db.Revisions.AsNoTracking()
            .Include(r => r.Student)
            .Where(r => !r.IsDone && r.DueOn <= on);

        if (User.IsInRole(Roles.Student))
        {
            var studentId = int.Parse(User.FindFirst("studentId")!.Value);
            query = query.Where(r => r.StudentId == studentId);
        }

        var items = await query
            .OrderBy(r => r.DueOn)
            .Select(r => new
            {
                r.Id,
                r.StudentId,
                StudentName = r.Student!.FullName,
                r.SurahName,
                r.FromAyah,
                r.ToAyah,
                r.DueOn,
                r.Stage,
                r.LastGrade,
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult> Complete(int id, CompleteRevisionRequest request)
    {
        try
        {
            var (completed, next) = await _hifz.CompleteRevisionAsync(
                id, request.Grade, request.CompletedOn ?? DateOnly.FromDateTime(DateTime.UtcNow));

            return Ok(new
            {
                completed = new { completed.Id, completed.SurahName, completed.LastGrade },
                next = new { next.Id, next.DueOn, next.Stage },
            });
        }
        catch (HifzRuleException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }
}
