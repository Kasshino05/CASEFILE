
using CASEFILE.Data;
using CASEFILE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Controllers;

public class ReportsController : Controller
{
    private readonly AppDbContext _context;

    private static readonly string[] ReportTypes =
    {
        "Investigation Report",
        "Evidence Analysis",
        "Technical Report",
        "Supplementary Report",
        "Final Report"
    };

    private static readonly string[] ReportStatuses =
    {
        "Draft",
        "Final"
    };

    public ReportsController(AppDbContext context)
    {
        _context = context;
    }

    // Display all reports, optionally filtered by investigation.
    public async Task<IActionResult> Index(int? caseId)
    {
        var query = _context.InvestigationReports
            .Include(r => r.Case)
            .AsQueryable();

        if (caseId.HasValue)
        {
            query = query.Where(r => r.CaseId == caseId.Value);
        }

        var reports = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.CaseId = caseId;

        if (caseId.HasValue)
        {
            ViewBag.Case = await _context.Cases
                .FirstOrDefaultAsync(c => c.Id == caseId.Value);
        }

        return View(reports);
    }

    // Display the form for creating a report.
    [HttpGet]
    public async Task<IActionResult> Create(int? caseId)
    {
        await LoadFormData();

        var report = new InvestigationReport();

        if (caseId.HasValue)
        {
            bool caseExists = await _context.Cases
                .AnyAsync(c => c.Id == caseId.Value);

            if (caseExists)
            {
                report.CaseId = caseId.Value;
            }
        }

        return View(report);
    }

    // Save a new report.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("ReportNumber,Title,ReportType,ExecutiveSummary,Findings,Conclusion,Recommendations,Author,Status,CaseId")]
        InvestigationReport report)
    {
        await ValidateReport(report);

        if (!ModelState.IsValid)
        {
            await LoadFormData();
            return View(report);
        }

        report.Id = 0;
        report.CreatedAt = DateTime.UtcNow;
        report.UpdatedAt = null;

        _context.InvestigationReports.Add(report);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Investigation report successfully created.";

        return RedirectToAction(
            nameof(Details),
            new { id = report.Id }
        );
    }

    // Display one report.
    public async Task<IActionResult> Details(int id)
    {
        var report = await _context.InvestigationReports
            .Include(r => r.Case)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report == null)
        {
            return NotFound();
        }

        return View(report);
    }

    // Display the edit form.
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var report = await _context.InvestigationReports
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report == null)
        {
            return NotFound();
        }

        await LoadFormData();

        return View(report);
    }

    // Save changes to an existing report.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,ReportNumber,Title,ReportType,ExecutiveSummary,Findings,Conclusion,Recommendations,Author,Status,CaseId")]
        InvestigationReport updatedReport)
    {
        if (id != updatedReport.Id)
        {
            return BadRequest();
        }

        var existingReport = await _context.InvestigationReports
            .FirstOrDefaultAsync(r => r.Id == id);

        if (existingReport == null)
        {
            return NotFound();
        }

        await ValidateReport(updatedReport, id);

        if (!ModelState.IsValid)
        {
            await LoadFormData();
            return View(updatedReport);
        }

        existingReport.ReportNumber = updatedReport.ReportNumber;
        existingReport.Title = updatedReport.Title;
        existingReport.ReportType = updatedReport.ReportType;
        existingReport.ExecutiveSummary = updatedReport.ExecutiveSummary;
        existingReport.Findings = updatedReport.Findings;
        existingReport.Conclusion = updatedReport.Conclusion;
        existingReport.Recommendations = updatedReport.Recommendations;
        existingReport.Author = updatedReport.Author;
        existingReport.Status = updatedReport.Status;
        existingReport.CaseId = updatedReport.CaseId;
        existingReport.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Investigation report successfully updated.";

        return RedirectToAction(
            nameof(Details),
            new { id = existingReport.Id }
        );
    }

    // Delete a report.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var report = await _context.InvestigationReports
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report == null)
        {
            return NotFound();
        }

        int caseId = report.CaseId;

        _context.InvestigationReports.Remove(report);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Investigation report successfully deleted.";

        return RedirectToAction(
            nameof(Index),
            new { caseId }
        );
    }

    // Validate report details and associated investigation.
    private async Task ValidateReport(
        InvestigationReport report,
        int? existingId = null)
    {
        bool caseExists = await _context.Cases
            .AnyAsync(c => c.Id == report.CaseId);

        if (!caseExists)
        {
            ModelState.AddModelError(
                nameof(report.CaseId),
                "Please select a valid investigation."
            );
        }

        bool reportNumberExists = await _context.InvestigationReports
            .AnyAsync(r =>
                r.ReportNumber == report.ReportNumber &&
                (!existingId.HasValue || r.Id != existingId.Value));

        if (reportNumberExists)
        {
            ModelState.AddModelError(
                nameof(report.ReportNumber),
                "This report number already exists."
            );
        }

        if (!ReportTypes.Contains(
                report.ReportType,
                StringComparer.Ordinal))
        {
            ModelState.AddModelError(
                nameof(report.ReportType),
                "Please select a valid report type."
            );
        }

        if (!ReportStatuses.Contains(
                report.Status,
                StringComparer.Ordinal))
        {
            ModelState.AddModelError(
                nameof(report.Status),
                "Please select a valid report status."
            );
        }
    }

    // Load dropdown options for report forms.
    private async Task LoadFormData()
    {
        var cases = await _context.Cases
            .OrderBy(c => c.ReferenceNumber)
            .ToListAsync();

        ViewBag.AvailableCases = cases.Select(c =>
            new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{c.ReferenceNumber} - {c.Title}"
            }).ToList();

        ViewBag.ReportTypes = ReportTypes.Select(type =>
            new SelectListItem
            {
                Value = type,
                Text = type
            }).ToList();

        ViewBag.ReportStatuses = ReportStatuses.Select(status =>
            new SelectListItem
            {
                Value = status,
                Text = status
            }).ToList();
    }
}
