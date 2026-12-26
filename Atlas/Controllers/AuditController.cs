using Atlas.Data;
using Atlas.Models.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Atlas.Controllers;

[Authorize(Roles = Roles.Administrator)]
public class AuditController : Controller
{
    private readonly AtlasDbContext _context;

    public AuditController(AtlasDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index() =>
        View(await _context.AuditEntries.OrderByDescending(a => a.AuditEntryId).Take(200).ToListAsync());
}
