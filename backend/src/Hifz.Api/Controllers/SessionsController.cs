using Hifz.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hifz.Api.Controllers;

public record RecordSessionRequest(
    int StudentId, DateOnly SessionDate, string SurahName, int FromAyah, int ToAyah, string Grade, string? Notes);

[ApiController]
[Route("api/sessions")]
[Authorize(Roles = "Teacher")]
public class SessionsController : ControllerBase
{
    private readonly HifzService _hifz;

    public SessionsController(HifzService hifz) => _hifz = hifz;

    [HttpPost]
    public async Task<ActionResult> Record(RecordSessionRequest request)
    {
        try
        {
            var (session, revision) = await _hifz.RecordSessionAsync(
                new SessionInput(request.StudentId, request.SessionDate, request.SurahName,
                    request.FromAyah, request.ToAyah, request.Grade, request.Notes),
                User.Identity?.Name ?? "unknown");

            return Ok(new
            {
                session = new
                {
                    session.Id,
                    session.StudentId,
                    session.SessionDate,
                    session.SurahName,
                    session.FromAyah,
                    session.ToAyah,
                    session.AyahCount,
                    session.Grade,
                },
                nextRevision = new { revision.Id, revision.DueOn, revision.Stage },
            });
        }
        catch (HifzRuleException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }
}
