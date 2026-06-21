using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TendersController : ControllerBase
{
    private readonly IAppDbContext _db;
    public TendersController(IAppDbContext db) => _db = db;

    /// <summary>Paged list of open tenders with optional filters.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? province,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = _db.Tenders
            .Where(t => t.TenderPeriodEnd == null || t.TenderPeriodEnd > DateTime.UtcNow);

        if (!string.IsNullOrWhiteSpace(province))
            query = query.Where(t => t.Province != null && t.Province.Contains(province));

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.Title.Contains(search) || (t.Description != null && t.Description.Contains(search)));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(t => t.TenderPeriodEnd)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new
            {
                t.Id, t.Ocid, t.Title, t.Province, t.Category,
                t.ProcuringEntityName, t.TenderPeriodEnd,
                t.HasBriefingSession, t.BriefingCompulsory, t.BriefingDate,
                t.EstimatedValue, t.Currency
            })
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var tender = await _db.Tenders.FirstOrDefaultAsync(t => t.Id == id);
        return tender is null ? NotFound() : Ok(tender);
    }
}
