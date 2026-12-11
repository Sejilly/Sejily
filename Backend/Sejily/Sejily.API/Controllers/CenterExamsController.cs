
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sejily.API.Application.ExamVerification;
using Sejily.API.Data;
using Sejily.API.DTOs.CenterExams;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.AccessRequest;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Interfaces;
using System.Security.Claims;
using System.Security.Cryptography;
using UglyToad.PdfPig;

namespace Sejily.API.Controllers;

[ApiController]
[Route("api/center-exams")]
[Authorize]
public class CenterExamsController : ControllerBase
{
    private readonly SejilyDbContext _context;
    private readonly IExamFileStorageService _fileStorage;
    private readonly IConfiguration _configuration;

    private readonly IExamSubmissionConfirmationHandler _confirmationHandler;

    public CenterExamsController(
        SejilyDbContext context,
        IExamFileStorageService fileStorage,
        IConfiguration configuration,
        IExamSubmissionConfirmationHandler confirmationHandler)
    {
        _context = context;
        _fileStorage = fileStorage;
        _configuration = configuration;
        _confirmationHandler = confirmationHandler;
    }



    // =====================================================
    // GET: api/center-exams/initial-data
    // Get data required to start a new exam submission
    // =====================================================

    [HttpGet("initial-data")]
    public async Task<IActionResult> GetExamSubmissionInitialData(
        CancellationToken cancellationToken)
    {
        // 1. Get logged-in doctor's ID.
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new
            {
                message = "Invalid user identity."
            });
        }

        // 2. Get doctor.
        var doctor = await _context.Doctors
            .FirstOrDefaultAsync(
                d => d.UserId == doctorId,
                cancellationToken);

        if (doctor == null)
        {
            return Forbid();
        }

        // 3. Doctor must be verified.
        if (!doctor.IsVerified)
        {
            return Forbid();
        }

        // 4. Get specialization.
        var specialization = doctor.Specialization.ToString();

        // 5. Determine report type using existing function.
        var reportType = GetReportType(specialization);

        if (reportType == null)
        {
            return BadRequest(new
            {
                message = "Doctor specialization is not supported for exam submission."
            });
        }

        // 6. Get doctor's workplaces.
        var workplaces = await _context
            .Set<DoctorWorkplace>()
            .Where(dw => dw.DoctorId == doctorId)
            .Select(dw => new
            {
                workplaceId = dw.Workplace.WorkplaceId,
                workplaceName = dw.Workplace.Name,
                workplaceType = dw.Workplace.Type.ToString()
            })
            .ToListAsync(cancellationToken);

        // 7. Return initial data.
        return Ok(new
        {
            specialization,
            reportType = reportType.Value.ToString(),
            workplaces
        });
    }

    // =====================================================
    // POST: api/center-exams
    // Create a Draft exam submission
    // =====================================================

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateExamSubmission(
        [FromForm] CreateExamSubmissionDto dto,
        CancellationToken cancellationToken)
    {
        // 1. Get logged-in doctor's UserId from JWT.
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new
            {
                message = "Invalid user identity."
            });
        }

        var now = DateTime.UtcNow;

        // 2. Get the doctor.
        var doctor = await _context.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(
                d => d.UserId == doctorId,
                cancellationToken);

        if (doctor == null)
        {
            return Forbid();
        }

        // 3. Doctor must be verified.
        if (!doctor.IsVerified)
        {
            return Forbid();
        }

        // 4. Validate files count.
        if (dto.Files == null ||
            dto.Files.Count < 1 ||
            dto.Files.Count > 5)
        {
            return BadRequest(new
            {
                message = "You must upload between 1 and 5 files."
            });
        }

        // 5. Validate that every file item and its PDF are provided.
        if (dto.Files.Any(f => f == null || f.File == null))
        {
            return BadRequest(new
            {
                message = "Each file must include a PDF file and its own exam information."
            });
        }

        // 6. Find the patient by National ID.
        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(
                p => p.User.NationalID == dto.NationalId,
                cancellationToken);

        if (patient == null)
        {
            return NotFound(new
            {
                message = "Patient was not found."
            });
        }

       /* // 7. Check doctor's access to this patient
        // from this exact workplace.
        var activeAccesses = await GetActiveAccessesAsync(
            doctorId,
            patient.UserId,
            dto.WorkplaceId,
            now,
            cancellationToken);

        if (activeAccesses.Count == 0)
        {
            return Forbid();
        }*/

        // 8. Check doctor-workplace relationship.
        var hasWorkplaceLink = await _context
            .Set<DoctorWorkplace>()
            .AnyAsync(
                dw => dw.DoctorId == doctorId &&
                      dw.WorkplaceId == dto.WorkplaceId,
                cancellationToken);

        if (!hasWorkplaceLink)
        {
            return Forbid();
        }

        // 9. Get workplace and validate its type.
        var workplace = await _context.Workplaces
            .FirstOrDefaultAsync(
                w => w.WorkplaceId == dto.WorkplaceId,
                cancellationToken);

        if (workplace == null)
        {
            return NotFound(new
            {
                message = "Workplace was not found."
            });
        }

        if (workplace.Type !=
            MedicalWorkplaceType.RadiologyAndLaboratoryCenter)
        {
            return BadRequest(new
            {
                message = "This workplace cannot submit exams."
            });
        }

        // 10. Determine report type from doctor's specialization.
        var reportType = GetReportType(
            doctor.Specialization.ToString());

        if (reportType == null)
        {
            return BadRequest(new
            {
                message = "Doctor specialization is not supported for exam submission."
            });
        }

        // 11. Validate every uploaded file and its own metadata.
        var validationErrors = new List<string>();

        for (int i = 0; i < dto.Files.Count; i++)
        {
            var fileDto = dto.Files[i];

            var error = ValidateExamFile(
                fileDto.File,
                fileDto.ExamName,
                fileDto.ProcedureDate,
                fileDto.BodyPart,
                reportType.Value);

            if (error != null)
            {
                validationErrors.Add(error);
            }
        }

        if (validationErrors.Count > 0)
        {
            return BadRequest(new
            {
                message = "One or more files are invalid.",
                errors = validationErrors
            });
        }

        // 12. Create the submission as Draft.
        var submission = new ExamSubmission
        {
            PatientId = patient.UserId,
            DoctorId = doctorId,
            WorkplaceId = dto.WorkplaceId,
            ReportType = reportType.Value,
            Status = ExamSubmissionStatus.Draft,
            CreatedAt = now
        };

        var savedFileRefs = new List<string>();

        try
        {
            // 13. Save each PDF and create its database record.
            for (int i = 0; i < dto.Files.Count; i++)
            {
                var fileDto = dto.Files[i];
                var file = fileDto.File;

                var fileHash = await CalculateFileHashAsync(
                    file,
                    cancellationToken);

                var fileRef = await _fileStorage.SaveFileAsync(
                    file,
                    cancellationToken);

                savedFileRefs.Add(fileRef);

                var examFile = new ExamFile
                {
                    ExamName = fileDto.ExamName.Trim(),

                    ProcedureDate =
                        fileDto.ProcedureDate.Date,

                    BodyPartEntered =
                        fileDto.BodyPart?.Trim(),

                    OriginalFileName =
                        Path.GetFileName(file.FileName),

                    FileRef = fileRef,
                    FileHash = fileHash,
                    FileSize = file.Length,

                    VerificationStatus =
                        ExamVerificationStatus.Draft,

                    ProcessingStatus =
                        ExamProcessingStatus.NotStarted
                };

                submission.Files.Add(examFile);
            }

            // 14. Save submission and files in database.
            _context.ExamSubmissions.Add(submission);

            await _context.SaveChangesAsync(
                cancellationToken);
        }
        catch
        {
            // Delete files if database saving fails.
            foreach (var fileRef in savedFileRefs)
            {
                try
                {
                    await _fileStorage.DeleteFileAsync(
                        fileRef,
                        cancellationToken);
                }
                catch
                {
                    // Cleanup failure should be logged.
                }
            }

            throw;
        }

        // 15. Return created Draft.
        return Ok(new
        {
            submissionId = submission.Id,
            status = submission.Status.ToString(),

            patient = new
            {
                maskedName = MaskName(patient.User.FullName),
                maskedNationalId =
                    MaskNationalId(patient.User.NationalID)
            },

            files = submission.Files.Select(f => new
            {
                fileId = f.Id,
                examName = f.ExamName,
                procedureDate = f.ProcedureDate,
                originalFileName = f.OriginalFileName,
                bodyPart = f.BodyPartEntered
            })
        });
    }


    // =====================================================
    // POST: api/center-exams/{submissionId}/confirm
    // Submit the Draft and close doctor's access
    // =====================================================

    [HttpPost("{submissionId:int}/confirm")]
    public async Task<IActionResult> ConfirmSubmission(
        int submissionId,
        CancellationToken cancellationToken)
    {
        // 1. Get logged-in doctor's UserId from JWT.
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new
            {
                message = "Invalid user identity."
            });
        }

        var now = DateTime.UtcNow;

        // 2. Get submission and its files.
        var submission = await _context.ExamSubmissions
            .Include(s => s.Files)
            .FirstOrDefaultAsync(
                s => s.Id == submissionId,
                cancellationToken);

        if (submission == null)
        {
            return NotFound(new
            {
                message = "Exam submission was not found."
            });
        }

        // 3. Only its owner doctor can submit it.
        if (submission.DoctorId != doctorId)
        {
            return Forbid();
        }

        // 4. Submission must still be Draft.
        if (submission.Status != ExamSubmissionStatus.Draft)
        {
            return BadRequest(new
            {
                message = "Only Draft submissions can be confirmed."
            });
        }

        // 5. Validate files.
        if (submission.Files == null ||
            submission.Files.Count < 1 ||
            submission.Files.Count > 5)
        {
            return BadRequest(new
            {
                message = "Submission must contain between 1 and 5 files."
            });
        }

        if (submission.Files.Any(
            f => f.VerificationStatus !=
                 ExamVerificationStatus.Draft))
        {
            return BadRequest(new
            {
                message = "All files must be in Draft status before submission."
            });
        }

        // 6. Check that doctor still has active access
        // to this patient from this workplace.
       /* var activeAccesses = await GetActiveAccessesAsync(
            doctorId,
            submission.PatientId,
            submission.WorkplaceId,
            now,
            cancellationToken);

        if (activeAccesses.Count == 0)
        {
            return Forbid();
        }*/

        // 7. Submit the exam.
        submission.Status = ExamSubmissionStatus.Submitted;
        submission.SubmittedAt = now;

        foreach (var file in submission.Files)
        {
            file.VerificationStatus =
                ExamVerificationStatus.Pending;

            file.SentAt = now;
        }

       /* // 8. Close the access after successful submission.
        foreach (var access in activeAccesses)
        {
            access.ClosedAt = now;
            access.ClosedByUserId = doctorId;
        }
       */
        // Queue the F7.4 notification intent before saving. The submission transition and outbox
        // rows are committed atomically; a dispatcher delivers the notification after commit.
        await _confirmationHandler.HandleAsync(submission.Id, cancellationToken);

        // Submission update, notification intents, and any future access closing are saved together.
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Exam submission was submitted successfully.",
            submissionId = submission.Id,
            status = submission.Status.ToString(),
            submittedAt = submission.SubmittedAt,
           // closedAccesses = activeAccesses.Count
        });
    }

    /// <summary>
    /// cancel
    /// </summary>
    /// <param name="submissionId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [HttpPost("{submissionId:int}/cancel")]
    public async Task<IActionResult> CancelSubmission(
        int submissionId,
        CancellationToken cancellationToken)
    {
        // 1. Get logged-in doctor's ID.
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new
            {
                message = "Invalid user identity."
            });
        }

        // 2. Find submission and its files.
        var submission = await _context.ExamSubmissions
            .Include(s => s.Files)
            .FirstOrDefaultAsync(
                s => s.Id == submissionId,
                cancellationToken);

        if (submission == null)
        {
            return NotFound(new
            {
                message = "Exam submission was not found."
            });
        }

        // 3. Check ownership.
        if (submission.DoctorId != doctorId)
        {
            return Forbid();
        }

        // 4. Only Draft submissions can be cancelled.
        if (submission.Status != ExamSubmissionStatus.Draft)
        {
            return BadRequest(new
            {
                message = "Only Draft submissions can be cancelled."
            });
        }

        // 5. Delete physical files.
        foreach (var file in submission.Files)
        {
            await _fileStorage.DeleteFileAsync(
                file.FileRef,
                cancellationToken);
        }

        // 6. Change submission status.
        submission.Status = ExamSubmissionStatus.Cancelled;

        // 7. Save changes.
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Exam submission was cancelled successfully.",
            submissionId = submission.Id,
            status = submission.Status.ToString()
        });
    }

    // =====================================================
    // GET: api/center-exams
    // Get all submitted exam submissions for the logged-in doctor
    // =====================================================

    [HttpGet("MyExamSubmissions")]
    public async Task<IActionResult> GetMyExamSubmissions(
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new { message = "Invalid user identity." });
        }

        var submissions = await _context.ExamSubmissions
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId &&
                        s.Status == ExamSubmissionStatus.Submitted)
            .Include(s => s.Patient)
                .ThenInclude(p => p.User)
            .Include(s => s.Workplace)
            .OrderByDescending(s => s.SubmittedAt)
            .ThenByDescending(s => s.Id)
            .Select(s => new
            {
                submissionId = s.Id,
                patientName = s.Patient.User.FullName,
                nationalId = s.Patient.User.NationalID,
                workplaceName = s.Workplace.Name,
                workplaceId = s.WorkplaceId,
                reportType = s.ReportType.ToString(),
                submittedAt = s.SubmittedAt
            })
            .ToListAsync(cancellationToken);

        var result = submissions.Select(s => new
        {
            s.submissionId,
            patientName = MaskName(s.patientName),
            maskedNationalId = MaskNationalId(s.nationalId),
            s.workplaceId,
            s.workplaceName,
            s.reportType,
            s.submittedAt
        });

        return Ok(result);
    }


    // =====================================================
    // GET: api/center-exams/{submissionId}
    // Get details and files for the popup
    // =====================================================

    [HttpGet("Details{submissionId:int}")]
    public async Task<IActionResult> GetExamSubmissionDetails(
        int submissionId,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new { message = "Invalid user identity." });
        }

        var submission = await _context.ExamSubmissions
            .AsNoTracking()
            .Include(s => s.Patient)
                .ThenInclude(p => p.User)
            .Include(s => s.Workplace)
            .Include(s => s.Files)
            .FirstOrDefaultAsync(
                s => s.Id == submissionId &&
                     s.DoctorId == doctorId &&
                     s.Status == ExamSubmissionStatus.Submitted,
                cancellationToken);

        if (submission == null)
        {
            return NotFound(new
            {
                message = "Submitted exam record was not found."
            });
        }

        return Ok(new
        {
            submissionId = submission.Id,
            patient = new
            {
                name = MaskName(submission.Patient.User.FullName),
                maskedNationalId = MaskNationalId(submission.Patient.User.NationalID)
            },
            workplace = new
            {
                workplaceId = submission.WorkplaceId,
                name = submission.Workplace.Name
            },
            reportType = submission.ReportType.ToString(),
            submittedAt = submission.SubmittedAt,
            files = submission.Files
                .OrderBy(f => f.Id)
                .Select(f => new
                {
                    fileId = f.Id,
                    examName = f.ExamName,
                    originalFileName = f.OriginalFileName,
                    procedureDate = f.ProcedureDate,
                    bodyPart = f.BodyPartEntered,
                    verificationStatus = f.VerificationStatus.ToString(),
                    verificationStatusArabic = GetVerificationStatusArabic(f.VerificationStatus),
                    sentAt = f.SentAt,
                    fileUrl = Url.Action(
                        nameof(DownloadExamFile),
                        "CenterExams",
                        new { submissionId = submission.Id, fileId = f.Id },
                        Request.Scheme)
                })
        });
    }


    // =====================================================
    // GET: api/center-exams/{submissionId}/files/{fileId}
    // Securely view/download a PDF belonging to this doctor
    // =====================================================

    [HttpGet("{submissionId:int}/files/{fileId:int}")]
    public async Task<IActionResult> DownloadExamFile(
        int submissionId,
        int fileId,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int doctorId))
        {
            return Unauthorized(new { message = "Invalid user identity." });
        }

        var file = await _context.Set<ExamFile>()
            .AsNoTracking()
            .Include(f => f.Submission)
            .FirstOrDefaultAsync(
                f => f.Id == fileId &&
                     f.SubmissionId == submissionId &&
                     f.Submission.DoctorId == doctorId &&
                     f.Submission.Status == ExamSubmissionStatus.Submitted,
                cancellationToken);

        if (file == null)
        {
            return NotFound(new { message = "Exam file was not found." });
        }

        var folderPath = _configuration["FileStorage:ExamFilesPath"]
            ?? Path.Combine(
                Directory.GetCurrentDirectory(),
                "PrivateFiles",
                "Exams");

        // FileRef is generated by the server; reject any unexpected path segments.
        if (string.IsNullOrWhiteSpace(file.FileRef) ||
            Path.GetFileName(file.FileRef) != file.FileRef)
        {
            return NotFound(new { message = "Exam file was not found." });
        }

        var filePath = Path.GetFullPath(Path.Combine(folderPath, file.FileRef));

        if (!System.IO.File.Exists(filePath))
        {
            return NotFound(new { message = "The stored exam file could not be found." });
        }

        return PhysicalFile(
            filePath,
            "application/pdf",
            file.OriginalFileName,
            enableRangeProcessing: true);
    }


    private static string GetVerificationStatusArabic(
        ExamVerificationStatus status)
    {
        return status switch
        {
            ExamVerificationStatus.Pending => "معلقة",
            ExamVerificationStatus.Verified => "تم التحقق",
            ExamVerificationStatus.Rejected => "لم تقبل",
            ExamVerificationStatus.Expired => "منتهية الصلاحية",
            _ => status.ToString()
        };
    }


    // =====================================================
    // Helper: Get active access records
    // =====================================================

    private async Task<List<Access>> GetActiveAccessesAsync(
        int doctorId,
        int patientId,
        int workplaceId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        return await _context.Set<Access>()
            .Include(a => a.Request)
            .Where(a =>
                a.Request.DoctorId == doctorId &&
                a.Request.RecipientPatientId == patientId &&
                a.Request.WorkplaceId == workplaceId &&

                // Ignore superseded requests.
                a.Request.SupersededByRequestId == null &&

                // Access must have started.
                a.StartAt <= now &&

                // Access must not be manually closed.
                a.ClosedAt == null &&

                // Permanent access has no ExpiresAt.
                (a.ExpiresAt == null || a.ExpiresAt > now) &&

                // Expiry must not have been processed.
                a.ExpiryProcessedAt == null
            )
            .ToListAsync(cancellationToken);
    }


    // =====================================================
    // Helper: Determine report type
    // =====================================================

    private static ExamReportType? GetReportType(
        string specialization)
    {
        if (string.IsNullOrWhiteSpace(specialization))
        {
            return null;
        }

        var value = specialization.Trim().ToLowerInvariant();

        if (value.Contains("laboratory") ||
            value.Contains("lab") ||
            value.Contains("تحاليل") ||
            value.Contains("معمل"))
        {
            return ExamReportType.Laboratory;
        }

        if (value.Contains("radiology") ||
            value.Contains("radiologist") ||
            value.Contains("أشعة") ||
            value.Contains("اشعة"))
        {
            return ExamReportType.Radiology;
        }

        return null;
    }


    // =====================================================
    // Helper: Validate PDF and metadata
    // =====================================================

    private static string? ValidateExamFile(
        IFormFile file,
        string examName,
        DateTime procedureDate,
        string? bodyPart,
        ExamReportType reportType)
    {
        if (file == null || file.Length == 0)
        {
            return "A file is missing or empty.";
        }

        if (string.IsNullOrWhiteSpace(examName))
        {
            return $"{file.FileName}: exam name is required.";
        }

        const long maxFileSize = 10 * 1024 * 1024;

        if (file.Length > maxFileSize)
        {
            return $"{file.FileName}: file exceeds 10 MB.";
        }

        if (!string.Equals(
            Path.GetExtension(file.FileName),
            ".pdf",
            StringComparison.OrdinalIgnoreCase))
        {
            return $"{file.FileName}: only PDF files are allowed.";
        }

        if (procedureDate.Date > DateTime.UtcNow.Date)
        {
            return $"{file.FileName}: procedure date cannot be in the future.";
        }

        if (reportType == ExamReportType.Laboratory &&
            !string.IsNullOrWhiteSpace(bodyPart))
        {
            return $"{file.FileName}: body part is only for radiology.";
        }

        try
        {
            using var stream = file.OpenReadStream();
            using var pdf = PdfDocument.Open(stream);

            if (pdf.NumberOfPages < 1)
            {
                return $"{file.FileName}: PDF has no pages.";
            }

            if (pdf.NumberOfPages > 20)
            {
                return $"{file.FileName}: PDF cannot exceed 20 pages.";
            }
        }
        catch
        {
            return $"{file.FileName}: invalid or unreadable PDF.";
        }

        return null;
    }


    // =====================================================
    // Helper: Calculate SHA256 hash
    // =====================================================

    private static async Task<string> CalculateFileHashAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        using var sha256 = SHA256.Create();

        var hash = await sha256.ComputeHashAsync(
            stream,
            cancellationToken);

        return Convert.ToHexString(hash);
    }


    // =====================================================
    // Helper: Mask National ID
    // =====================================================

    private static string MaskNationalId(string nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId))
            return "**************";

        if (nationalId.Length <= 4)
            return new string('*', nationalId.Length);

        return new string('*', nationalId.Length - 4)
               + nationalId[^4..];
    }


    // =====================================================
    // Helper: Mask patient name
    // =====================================================

    private static string MaskName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "****";

        var parts = name.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 1)
            return parts[0];

        return parts[0] + " " + string.Join(" ",
            parts.Skip(1).Select(part =>
                part[0] + new string('*', part.Length - 1)));
    }
}
