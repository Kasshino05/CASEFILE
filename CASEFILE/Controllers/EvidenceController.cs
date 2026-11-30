
using System.Security.Cryptography;
using CASEFILE.Data;
using CASEFILE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CASEFILE.Controllers;

[Authorize(Policy = "InvestigatorAccess")]
public class EvidenceController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<EvidenceController> _logger;

    private const long MaxFileSizeBytes = 25 * 1024 * 1024;
    private const long MaxRequestSizeBytes = MaxFileSizeBytes + 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".txt",
            ".csv",
            ".json",
            ".xml",
            ".log",
            ".jpg",
            ".jpeg",
            ".png",
            ".gif",
            ".doc",
            ".docx",
            ".xls",
            ".xlsx",
            ".ppt",
            ".pptx",
            ".zip",
            ".pcap",
            ".pcapng",
            ".evtx"
        };

    public EvidenceController(
        AppDbContext context,
        IWebHostEnvironment environment,
        ILogger<EvidenceController> logger)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var evidence = await _context.Evidence
            .Include(e => e.Case)
            .OrderByDescending(e => e.RegisteredAt)
            .ToListAsync();

        return View(evidence);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? caseId)
    {
        await LoadCases();

        var newEvidence = new Evidence();

        if (caseId.HasValue)
        {
            bool caseExists = await _context.Cases
                .AnyAsync(c => c.Id == caseId.Value);

            if (caseExists)
            {
                newEvidence.CaseId = caseId.Value;
            }
        }

        return View(newEvidence);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSizeBytes)]
    public async Task<IActionResult> Create(
        [Bind("EvidenceNumber,Title,Description,CaseId,CollectedAt,Notes")]
        Evidence newEvidence,
        IFormFile? file)
    {
        bool evidenceNumberExists = await _context.Evidence
            .AnyAsync(e => e.EvidenceNumber == newEvidence.EvidenceNumber);

        if (evidenceNumberExists)
        {
            ModelState.AddModelError(
                nameof(newEvidence.EvidenceNumber),
                "This evidence number already exists.");
        }

        bool caseExists = await _context.Cases
            .AnyAsync(c => c.Id == newEvidence.CaseId);

        if (!caseExists)
        {
            ModelState.AddModelError(
                nameof(newEvidence.CaseId),
                "Please select a valid investigation.");
        }

        string? extension = null;
        string? originalFileName = null;

        if (file != null)
        {
            if (file.Length == 0)
            {
                ModelState.AddModelError(
                    "file",
                    "The uploaded file is empty.");
            }
            else if (file.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError(
                    "file",
                    "Files cannot exceed 25 MB.");
            }

            extension = Path.GetExtension(file.FileName);

            if (!AllowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(
                    "file",
                    "This file extension is not permitted.");
            }

            originalFileName = Path.GetFileName(
                file.FileName.Replace('\\', '/'));

            if (originalFileName.Length > 255)
            {
                ModelState.AddModelError(
                    "file",
                    "The original filename cannot exceed 255 characters.");
            }

            if (file.Length > 0 &&
                file.Length <= MaxFileSizeBytes &&
                AllowedExtensions.Contains(extension))
            {
                bool contentIsValid =
                    await ValidateFileContentAsync(file, extension);

                if (!contentIsValid)
                {
                    ModelState.AddModelError(
                        "file",
                        "The file contents do not match the selected file type.");
                }
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadCases();
            return View(newEvidence);
        }

        newEvidence.RegisteredAt = DateTime.UtcNow;

        string? savedFilePath = null;

        try
        {
            if (file != null && extension != null)
            {
                string storageDirectory = GetStorageDirectory();

                Directory.CreateDirectory(storageDirectory);

                string storedFileName =
                    $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";

                savedFilePath = Path.Combine(
                    storageDirectory,
                    storedFileName);

                await using (var fileStream = new FileStream(
                    savedFilePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    await file.CopyToAsync(fileStream);
                }

                await using (var hashStream = new FileStream(
                    savedFilePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read))
                {
                    byte[] hash = await SHA256.HashDataAsync(hashStream);

                    newEvidence.Sha256Hash = Convert.ToHexString(hash);
                }

                newEvidence.OriginalFileName = originalFileName;
                newEvidence.StoredFileName = storedFileName;

                // Never trust the content type supplied by the browser.
                newEvidence.ContentType = "application/octet-stream";

                newEvidence.FileSizeBytes = file.Length;
            }

            _context.Evidence.Add(newEvidence);

            await _context.SaveChangesAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to register evidence record {EvidenceNumber}.",
                newEvidence.EvidenceNumber);

            if (savedFilePath != null &&
                System.IO.File.Exists(savedFilePath))
            {
                try
                {
                    System.IO.File.Delete(savedFilePath);
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(
                        cleanupException,
                        "Failed to remove an incomplete evidence upload at {FilePath}.",
                        savedFilePath);
                }
            }

            ModelState.AddModelError(
                string.Empty,
                "The evidence record could not be saved. Please try again.");

            await LoadCases();
            return View(newEvidence);
        }

        TempData["Success"] = "Evidence successfully registered.";

        return RedirectToAction(
            nameof(Details),
            new { id = newEvidence.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var evidence = await _context.Evidence
            .Include(e => e.Case)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evidence == null)
        {
            return NotFound();
        }

        return View(evidence);
    }

    public async Task<IActionResult> Download(int id)
    {
        var evidence = await _context.Evidence
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evidence == null ||
            string.IsNullOrWhiteSpace(evidence.StoredFileName))
        {
            return NotFound();
        }

        string safeFileName = Path.GetFileName(evidence.StoredFileName);

        if (safeFileName != evidence.StoredFileName)
        {
            _logger.LogWarning(
                "Invalid stored filename detected for evidence record {EvidenceId}.",
                id);

            return BadRequest();
        }

        string filePath = Path.Combine(
            GetStorageDirectory(),
            safeFileName);

        if (!System.IO.File.Exists(filePath))
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(evidence.Sha256Hash) ||
            evidence.Sha256Hash.Length != 64)
        {
            _logger.LogError(
                "Missing or invalid SHA-256 hash for evidence record {EvidenceId}.",
                id);

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        try
        {
            byte[] actualHash = await SHA256.HashDataAsync(stream);
            byte[] expectedHash;

            try
            {
                expectedHash = Convert.FromHexString(evidence.Sha256Hash);
            }
            catch (FormatException)
            {
                _logger.LogError(
                    "Invalid SHA-256 value stored for evidence record {EvidenceId}.",
                    id);

                await stream.DisposeAsync();

                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            if (!CryptographicOperations.FixedTimeEquals(
                    actualHash,
                    expectedHash))
            {
                _logger.LogError(
                    "SHA-256 integrity verification failed for evidence record {EvidenceId}.",
                    id);

                await stream.DisposeAsync();

                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            stream.Position = 0;

            string downloadName = string.IsNullOrWhiteSpace(evidence.OriginalFileName)
                ? "evidence-file"
                : Path.GetFileName(evidence.OriginalFileName);

            return File(
                stream,
                "application/octet-stream",
                downloadName);
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var evidence = await _context.Evidence
            .FirstOrDefaultAsync(e => e.Id == id);

        if (evidence == null)
        {
            return NotFound();
        }

        string? filePath = null;

        if (!string.IsNullOrWhiteSpace(evidence.StoredFileName))
        {
            string safeFileName = Path.GetFileName(
                evidence.StoredFileName);

            if (safeFileName == evidence.StoredFileName)
            {
                filePath = Path.Combine(
                    GetStorageDirectory(),
                    safeFileName);
            }
            else
            {
                _logger.LogWarning(
                    "Invalid stored filename encountered while deleting evidence record {EvidenceId}.",
                    id);
            }
        }

        _context.Evidence.Remove(evidence);

        await _context.SaveChangesAsync();

        if (filePath != null &&
            System.IO.File.Exists(filePath))
        {
            try
            {
                System.IO.File.Delete(filePath);
            }
            catch (Exception exception)
            {
                // The database record is already deleted.
                // Log the orphaned file for later cleanup.
                _logger.LogError(
                    exception,
                    "Evidence record {EvidenceId} was deleted, but its stored file could not be removed.",
                    id);
            }
        }

        TempData["Success"] = "Evidence record deleted.";

        return RedirectToAction(nameof(Index));
    }

    private static async Task<bool> ValidateFileContentAsync(
        IFormFile file,
        string extension)
    {
        await using var stream = file.OpenReadStream();

        byte[] header = new byte[8];

        int bytesRead = await stream.ReadAsync(header.AsMemory());

        bool HasHeader(params byte[] signature)
        {
            return bytesRead >= signature.Length &&
                   header.AsSpan(0, signature.Length)
                       .SequenceEqual(signature);
        }

        switch (extension.ToLowerInvariant())
        {
            case ".pdf":
                return HasHeader(0x25, 0x50, 0x44, 0x46, 0x2D);

            case ".png":
                return HasHeader(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);

            case ".jpg":
            case ".jpeg":
                return HasHeader(0xFF, 0xD8, 0xFF);

            case ".gif":
                return HasHeader(0x47, 0x49, 0x46, 0x38, 0x37, 0x61) ||
                       HasHeader(0x47, 0x49, 0x46, 0x38, 0x39, 0x61);

            case ".zip":
            case ".docx":
            case ".xlsx":
            case ".pptx":
                return HasHeader(0x50, 0x4B, 0x03, 0x04) ||
                       HasHeader(0x50, 0x4B, 0x05, 0x06) ||
                       HasHeader(0x50, 0x4B, 0x07, 0x08);

            case ".doc":
            case ".xls":
            case ".ppt":
                return HasHeader(
                    0xD0, 0xCF, 0x11, 0xE0,
                    0xA1, 0xB1, 0x1A, 0xE1);

            case ".pcap":
                return HasHeader(0xA1, 0xB2, 0xC3, 0xD4) ||
                       HasHeader(0xD4, 0xC3, 0xB2, 0xA1) ||
                       HasHeader(0xA1, 0xB2, 0x3C, 0x4D) ||
                       HasHeader(0x4D, 0x3C, 0xB2, 0xA1);

            case ".pcapng":
                return HasHeader(0x0A, 0x0D, 0x0D, 0x0A);

            case ".evtx":
                return HasHeader(
                    0x45, 0x6C, 0x66, 0x46,
                    0x69, 0x6C, 0x65, 0x00);

            case ".txt":
            case ".csv":
            case ".json":
            case ".xml":
            case ".log":
                stream.Position = 0;

                byte[] sample = new byte[Math.Min(
                    8192,
                    (int)file.Length)];

                int sampleLength = await stream.ReadAsync(sample.AsMemory());

                return !sample.AsSpan(0, sampleLength).Contains((byte)0);

            default:
                return false;
        }
    }

    private async Task LoadCases()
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
    }

    private string GetStorageDirectory()
    {
        return Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "EvidenceFiles");
    }
}
