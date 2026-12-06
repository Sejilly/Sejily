using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sejily.API.Data;
using Sejily.API.DTOs.CenterExams;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.F7Request;
using Sejily.API.Services.Interfaces;
using System.Security.Claims;
using System.Security.Cryptography;
using UglyToad.PdfPig;

namespace Sejily.API.Controllers
{
    [ApiController]
    [Route("api/center-exams")]
    [Authorize]
    public class CenterExamsController : ControllerBase
    {
        private readonly SejilyDbContext _context;
        private readonly IExamFileStorageService _fileStorage;

        public CenterExamsController(
            SejilyDbContext context,
            IExamFileStorageService fileStorage)
        {
            _context = context;
            _fileStorage = fileStorage;
        }

        // POST: api/center-exams
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CreateSubmission(
            [FromForm] CreateExamSubmissionDto dto,
            CancellationToken cancellationToken)
        {
            // 1. Get the logged-in doctor's ID from JWT.
            var userIdClaim = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out int doctorUserId))
            {
                return Unauthorized(new
                {
                    message = "Invalid user token."
                });
            }

            // 2. Get the doctor from database.
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(
                    d => d.UserId == doctorUserId,
                    cancellationToken);

            if (doctor == null)
            {
                return Forbid();
            }

            // 3. Doctor must be verified.
            if (!doctor.IsVerified)
            {
                return BadRequest(new
                {
                    message = "Doctor account is not verified."
                });
            }

            // 4. Check that the workplace belongs to this doctor.
           /* var doctorWorkplace = await _context.DoctorWorkplace
                .Include(dw => dw.Workplace)
                .FirstOrDefaultAsync(
                    dw => dw.DoctorId == doctor.UserId &&
                          dw.WorkplaceId == dto.WorkplaceId,
                    cancellationToken);

            if (doctorWorkplace == null)
            {
                return BadRequest(new
                {
                    message = "This workplace is not assigned to the doctor."
                });
            }
           
            // 5. Check workplace type.
            if (doctorWorkplace.Workplace.Type !=
                MedicalWorkplaceType.RadiologyAndLaboratoryCenter)
            {
                return BadRequest(new
                {
                    message = "This workplace cannot submit exam files."
                });
            }
           */
            // 6. Determine report type from doctor's specialization.
            var reportType = GetReportType(doctor.Specialization);

            if (reportType == null)
            {
                return BadRequest(new
                {
                    message = "Doctor specialization is not supported."
                });
            }

            // 7. Find patient using National ID.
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

            // 8. Validate files count.
            if (dto.Files == null ||
                dto.Files.Count < 1 ||
                dto.Files.Count > 5)
            {
                return BadRequest(new
                {
                    message = "You must upload between 1 and 5 files."
                });
            }

            // 9. Validate each file before saving anything.
            var validationErrors = new List<string>();

            foreach (var item in dto.Files)
            {
                var error = ValidateExamFile(item, reportType.Value);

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

            // 10. Create the submission as Draft.
            var submission = new ExamSubmission
            {
                PatientId = patient.UserId,
                DoctorId = doctor.UserId,
                WorkplaceId = dto.WorkplaceId,
                ReportType = reportType.Value,
                Status = ExamSubmissionStatus.Draft,
                CreatedAt = DateTime.UtcNow
            };

            var savedFileRefs = new List<string>();

            try
            {
                // 11. Save each PDF and create its database record.
                foreach (var item in dto.Files)
                {
                    var fileHash = await CalculateFileHashAsync(
                        item.File,
                        cancellationToken);

                    var fileRef = await _fileStorage.SaveFileAsync(
                        item.File,
                        cancellationToken);

                    savedFileRefs.Add(fileRef);

                    var examFile = new ExamFile
                    {
                        ExamName = item.ExamName.Trim(),
                        ProcedureDate = item.ProcedureDate.Date,
                        BodyPartEntered = item.BodyPart?.Trim(),
                        OriginalFileName = Path.GetFileName(
                            item.File.FileName),
                        FileRef = fileRef,
                        FileHash = fileHash,
                        FileSize = item.File.Length,
                        VerificationStatus =
                            ExamVerificationStatus.Draft,
                        ProcessingStatus =
                            ExamProcessingStatus.NotStarted
                    };

                    submission.Files.Add(examFile);
                }

                // 12. Save submission and all files in database.
                _context.ExamSubmissions.Add(submission);

                await _context.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // If database saving fails, delete uploaded files.
                foreach (var fileRef in savedFileRefs)
                {
                    await _fileStorage.DeleteFileAsync(
                        fileRef,
                        cancellationToken);
                }

                throw;
            }

            // 13. Return masked patient info and uploaded files.
            var response = new CreateExamSubmissionResponseDto
            {
                SubmissionId = submission.Id,
                Status = submission.Status.ToString(),

                Patient = new ExamPatientInfoDto
                {
                    MaskedName = MaskName(patient.User.FullName),
                    MaskedNationalId = MaskNationalId(dto.NationalId)
                },

                Files = submission.Files.Select(file =>
                    new UploadedExamFileDto
                    {
                        FileId = file.Id,
                        ExamName = file.ExamName,
                        ProcedureDate = file.ProcedureDate,
                        OriginalFileName = file.OriginalFileName,
                        BodyPart = file.BodyPartEntered
                    }).ToList()
            };

            return Ok(response);
        }

        // Determine exam type from doctor's specialization.
        private static ExamReportType? GetReportType(
            string specialization)
        {
            if (specialization.Contains(
                "تحاليل",
                StringComparison.OrdinalIgnoreCase) ||
                specialization.Contains(
                "Laboratory",
                StringComparison.OrdinalIgnoreCase) ||
                specialization.Contains(
                "Lab",
                StringComparison.OrdinalIgnoreCase))
            {
                return ExamReportType.Laboratory;
            }

            if (specialization.Contains(
                "أشعة",
                StringComparison.OrdinalIgnoreCase) ||
                specialization.Contains(
                "Radiology",
                StringComparison.OrdinalIgnoreCase))
            {
                return ExamReportType.Radiology;
            }

            return null;
        }

        // Validate PDF metadata and content.
        private static string? ValidateExamFile(
            ExamFileUploadDto item,
            ExamReportType reportType)
        {
            if (item.File == null || item.File.Length == 0)
            {
                return "A file is missing or empty.";
            }

            // Maximum 10 MB.
            const long maxFileSize = 10 * 1024 * 1024;

            if (item.File.Length > maxFileSize)
            {
                return $"{item.File.FileName}: file exceeds 10 MB.";
            }

            // Check extension.
            if (!string.Equals(
                Path.GetExtension(item.File.FileName),
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
            {
                return $"{item.File.FileName}: only PDF files are allowed.";
            }

            // Body part is for radiology only.
            if (reportType == ExamReportType.Laboratory &&
                !string.IsNullOrWhiteSpace(item.BodyPart))
            {
                return $"{item.File.FileName}: body part is only for radiology.";
            }

            // Procedure date cannot be in the future.
            if (item.ProcedureDate.Date > DateTime.UtcNow.Date)
            {
                return $"{item.File.FileName}: procedure date cannot be in the future.";
            }

            try
            {
                using var stream = item.File.OpenReadStream();

                using var pdf = PdfDocument.Open(stream);

                if (pdf.NumberOfPages > 20)
                {
                    return $"{item.File.FileName}: PDF cannot exceed 20 pages.";
                }

                if (pdf.NumberOfPages < 1)
                {
                    return $"{item.File.FileName}: PDF has no pages.";
                }
            }
            catch
            {
                return $"{item.File.FileName}: invalid or unreadable PDF.";
            }

            return null;
        }

        // Calculate SHA256 hash for duplicate detection.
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

        private static string MaskNationalId(string nationalId)
        {
            if (nationalId.Length != 14)
                return "**************";

            return new string('*', 10) + nationalId[^4..];
        }

        private static string MaskName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return "********";

            var parts = fullName.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            return string.Join(" ", parts.Select(part =>
                part.Length == 1
                    ? "*"
                    : part[0] + new string('*', part.Length - 1)));
        }
    }
}