
using CASEFILE.Data;
using CASEFILE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Controllers;

[Authorize(Policy = "InvestigatorAccess")]
public class TimelineController : Controller
{
    private readonly AppDbContext _context;

    private static readonly string[] Categories =
    {
        "Observation",
        "Interview",
        "Evidence Collection",
        "Digital Activity",
        "Investigation Action",
        "Other"
    };

    public TimelineController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? caseId)
    {
        var query = _context.TimelineEvents
            .AsNoTracking()
            .Include(t => t.Case)
            .AsQueryable();

        if (caseId.HasValue)
        {
            query = query.Where(t => t.CaseId == caseId.Value);
        }

        var events = await query
            .OrderByDescending(t => t.EventDate)
            .ToListAsync();

        ViewBag.CaseId = caseId;

        if (caseId.HasValue)
        {
            ViewBag.Case = await _context.Cases
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == caseId.Value);
        }

        return View(events);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? caseId)
    {
        await LoadFormData();

        var timelineEvent = new TimelineEvent();

        if (caseId.HasValue)
        {
            bool caseExists = await _context.Cases
                .AnyAsync(c => c.Id == caseId.Value);

            if (caseExists)
            {
                timelineEvent.CaseId = caseId.Value;
            }
        }

        return View(timelineEvent);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Title,Description,Category,EventDate,RecordedBy,Notes,CaseId")]
        TimelineEvent timelineEvent)
    {
        await ValidateEvent(timelineEvent);

        if (!ModelState.IsValid)
        {
            await LoadFormData();
            return View(timelineEvent);
        }

        timelineEvent.RecordedAt = DateTime.UtcNow;

        _context.TimelineEvents.Add(timelineEvent);
        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Timeline event successfully registered.";

        return RedirectToAction(
            nameof(Details),
            new { id = timelineEvent.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var timelineEvent = await _context.TimelineEvents
            .AsNoTracking()
            .Include(t => t.Case)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (timelineEvent == null)
        {
            return NotFound();
        }

        return View(timelineEvent);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var timelineEvent = await _context.TimelineEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        if (timelineEvent == null)
        {
            return NotFound();
        }

        await LoadFormData();

        return View(timelineEvent);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Title,Description,Category,EventDate,RecordedBy,Notes,CaseId")]
        TimelineEvent updatedEvent)
    {
        if (id != updatedEvent.Id)
        {
            return BadRequest();
        }

        var existingEvent = await _context.TimelineEvents
            .FirstOrDefaultAsync(t => t.Id == id);

        if (existingEvent == null)
        {
            return NotFound();
        }

        await ValidateEvent(updatedEvent);

        if (!ModelState.IsValid)
        {
            await LoadFormData();
            return View(updatedEvent);
        }

        existingEvent.Title = updatedEvent.Title;
        existingEvent.Description = updatedEvent.Description;
        existingEvent.Category = updatedEvent.Category;
        existingEvent.EventDate = updatedEvent.EventDate;
        existingEvent.RecordedBy = updatedEvent.RecordedBy;
        existingEvent.Notes = updatedEvent.Notes;
        existingEvent.CaseId = updatedEvent.CaseId;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Timeline event successfully updated.";

        return RedirectToAction(
            nameof(Details),
            new { id = existingEvent.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var timelineEvent = await _context.TimelineEvents
            .FirstOrDefaultAsync(t => t.Id == id);

        if (timelineEvent == null)
        {
            return NotFound();
        }

        int caseId = timelineEvent.CaseId;

        _context.TimelineEvents.Remove(timelineEvent);
        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Timeline event successfully deleted.";

        return RedirectToAction(
            nameof(Index),
            new { caseId });
    }

    private async Task ValidateEvent(TimelineEvent timelineEvent)
    {
        bool caseExists = await _context.Cases
            .AnyAsync(c => c.Id == timelineEvent.CaseId);

        if (!caseExists)
        {
            ModelState.AddModelError(
                nameof(timelineEvent.CaseId),
                "Please select a valid investigation.");
        }

        if (string.IsNullOrWhiteSpace(timelineEvent.Category) ||
            !Categories.Contains(
                timelineEvent.Category,
                StringComparer.Ordinal))
        {
            ModelState.AddModelError(
                nameof(timelineEvent.Category),
                "Please select a valid event category.");
        }
    }

    private async Task LoadFormData()
    {
        var cases = await _context.Cases
            .AsNoTracking()
            .OrderBy(c => c.ReferenceNumber)
            .ToListAsync();

        ViewBag.AvailableCases = cases.Select(c =>
            new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{c.ReferenceNumber} - {c.Title}"
            }).ToList();

        ViewBag.Categories = Categories.Select(category =>
            new SelectListItem
            {
                Value = category,
                Text = category
            }).ToList();
    }
}
