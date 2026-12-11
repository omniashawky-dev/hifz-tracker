using Hifz.Api.Data;
using Hifz.Api.Models;
using Hifz.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hifz.Api.Controllers;

public record CreateStudentRequest(string FullName, string? GuardianName, string? Level);

[ApiController]
[Route("api/students")]
[Authorize]
public class StudentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly HifzService _hifz;

    public StudentsController(AppDbContext db, HifzService hifz)
    {
        _db = db;
        _hifz = hifz;
    }

    [HttpGet]
    public async Task<ActionResult> List()
    {
        var students = await _db.Students.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.FullName)
            .ToListAsync();

        var result = new List<object>();
        foreach (var student in students)
        {
            var progress = await _hifz.GetProgressAsync(student.Id);
            result.Add(progress);
        }

        return Ok(result);
    }

    [HttpGet("{id:int}/progress")]
    public async Task<ActionResult> Progress(int id)
    {
        try
        {
            return Ok(await _hifz.GetProgressAsync(id));
        }
        catch (HifzRuleException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult> Create(CreateStudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return BadRequest(new { message = "Full name is required." });
        }

        var student = new Student
        {
            FullName = request.FullName.Trim(),
            GuardianName = request.GuardianName,
            Level = string.IsNullOrWhiteSpace(request.Level) ? "Beginner" : request.Level!,
        };

        _db.Students.Add(student);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Progress), new { id = student.Id }, new { student.Id, student.FullName, student.Level });
    }
}
