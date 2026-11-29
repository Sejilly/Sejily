
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sejily.API.Data;
using Sejily.API.DTOs.AccessRequests;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.AccessRequest;
using System.Data;
using System.Security.Claims;

namespace Sejily.API.Controllers;

[ApiController]
[Route("api/access-requests")]
[Authorize(Policy = "DoctorOnly")]
public class AccessRequestsDev1Controller : ControllerBase
{
    private readonly SejilyDbContext _context;

    public AccessRequestsDev1Controller(SejilyDbContext context)
    {
        _context = context;
    }

    private const int RequestValidityHours = 48;
    private const int EmergencyValidityHours = 48;

    private const string DeclarationVersion = "v1";

    private const string DeclarationText =
        "أقر بأن هذه حالة طوارئ طبية تستدعي الوصول لسجل المريض دون موافقته المسبقة، وأن هذا الدخول سيتم تسجيله ومراجعته.";



    // =========================================================
    // 2. PREVIEW REQUEST
    // Used when the doctor clicks Next in step 1
    // =========================================================

    [HttpPost("preview")]
    public async Task<IActionResult> PreviewRequest(
        AccessRequestPreviewDto request)
    {
        var doctorResult = await GetVerifiedDoctorAsync();

        if (doctorResult.Error != null)
            return doctorResult.Error;

        var doctor = doctorResult.Doctor!;

        if (!Enum.IsDefined(typeof(AccessType), request.AccessType))
        {
            return BadRequest(new
            {
                message = "Invalid access type."
            });
        }

        var workplace = await _context.Workplaces
            .FirstOrDefaultAsync(w =>
                w.WorkplaceId == request.WorkplaceId);

        if (workplace == null)
        {
            return NotFound(new
            {
                message = "Workplace not found."
            });
        }

        var doctorWorksThere = await _context.Set<DoctorWorkplace>()
            .AnyAsync(dw =>
                dw.DoctorId == doctor.UserId &&
                dw.WorkplaceId == request.WorkplaceId);

        if (!doctorWorksThere)
        {
            return Forbid();
        }

        // Emergency access is allowed only from government hospitals.
        if (request.AccessType == AccessType.Emergency &&
            workplace.Type != MedicalWorkplaceType.GovernmentHospital)
        {
            return BadRequest(new
            {
                message = "Emergency access is allowed only from government hospitals."
            });
        }

        var patient = await _context.Users
            .Where(u => u.NationalID == request.NationalId)
            .Where(u => _context.Patients.Any(p => p.UserId == u.Id))
            .Select(u => new
            {
                PatientId = u.Id,
                u.FullName
            })
            .FirstOrDefaultAsync();

        if (patient == null)
        {
            return NotFound(new
            {
                message = "No patient was found with this National ID."
            });
        }

        if (patient.PatientId == doctor.UserId)
        {
            return BadRequest(new
            {
                message = "You cannot request access to your own patient record."
            });
        }

        // This is the date/time displayed in the confirmation step.
        var requestDateTime = DateTime.UtcNow;

        return Ok(new
        {
            DoctorName = doctor.User.FullName,
            Specialization = doctor.Specialization,

            WorkplaceId = workplace.WorkplaceId,      //for front
            WorkplaceName = workplace.Name,

            AccessType = request.AccessType.ToString(),

            PatientId = patient.PatientId,          //for front
            MaskedPatientName = MaskName(patient.FullName),

            RequestDateTime = requestDateTime
        });
    }


    // =========================================================
    // 3. SEND NORMAL ACCESS REQUEST
    // Used when the doctor confirms a normal request
    // =========================================================

    [HttpPost("normal")]
    public async Task<IActionResult> SendNormalRequest(
        NormalAccessRequestDto request)
    {
        var doctorResult = await GetVerifiedDoctorAsync();

        if (doctorResult.Error != null)
            return doctorResult.Error;

        var doctor = doctorResult.Doctor!;

        var validationError = await ValidatePatientAndWorkplaceAsync(
            doctor.UserId,
            request.PatientId,
            request.WorkplaceId);

        if (validationError != null)
            return validationError;

        var now = DateTime.UtcNow;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var hasPendingRequest = await _context.AccessRequests
            .AnyAsync(r =>
                r.DoctorId == doctor.UserId &&
                r.RecipientPatientId == request.PatientId &&
                r.WorkplaceId == request.WorkplaceId &&
                r.AccessType == AccessType.Normal &&
                r.Decision == null &&
                r.SupersededByRequestId == null &&
                r.SentAt > now.AddHours(-RequestValidityHours) &&
                r.Access == null);

        if (hasPendingRequest)
        {
            return Conflict(new
            {
                message = "A pending normal access request already exists."
            });
        }

        var hasActiveAccess = await _context.AccessRequests
            .Where(r =>
                r.DoctorId == doctor.UserId &&
                r.RecipientPatientId == request.PatientId &&
                r.WorkplaceId == request.WorkplaceId)
            .AnyAsync(r =>
                r.Access != null &&
                r.Access.ClosedAt == null &&
                (r.Access.ExpiresAt == null ||
                 r.Access.ExpiresAt > now));

        if (hasActiveAccess)
        {
            return Conflict(new
            {
                message = "An active access already exists."
            });
        }

        var accessRequest = new AccessRequest
        {
            DoctorId = doctor.UserId,
            RecipientPatientId = request.PatientId,
            WorkplaceId = request.WorkplaceId,

            AccessType = AccessType.Normal,

            Decision = null,
            RespondedByUserId = null,
            DecidedAt = null,

            SentAt = now
        };

        _context.AccessRequests.Add(accessRequest);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            message = "Normal access request sent successfully.",

            RequestId = accessRequest.RequestId,

            Status = "Pending",
            AccessType = accessRequest.AccessType.ToString(),

            SentAt = accessRequest.SentAt,
            ExpiresAt = accessRequest.SentAt.AddHours(
                RequestValidityHours)
        });
    }


    // =========================================================
    // 4. SEND EMERGENCY ACCESS REQUEST
    // Used when the doctor confirms an emergency request
    // =========================================================

    [HttpPost("emergency")]
    public async Task<IActionResult> SendEmergencyRequest(
        EmergencyAccessRequestDto request)
    {
        var doctorResult = await GetVerifiedDoctorAsync();

        if (doctorResult.Error != null)
            return doctorResult.Error;

        var doctor = doctorResult.Doctor!;

        if (!request.DeclarationAccepted)
        {
            return BadRequest(new
            {
                message = "You must accept the emergency declaration first."   //later
            }); 
        }

        var validationError = await ValidatePatientAndWorkplaceAsync(
            doctor.UserId,
            request.PatientId,
            request.WorkplaceId);

        if (validationError != null)
            return validationError;

        var isGovernmentHospital = await _context.Workplaces
            .AnyAsync(w =>
                w.WorkplaceId == request.WorkplaceId &&
                w.Type == MedicalWorkplaceType.GovernmentHospital);

        if (!isGovernmentHospital)
        {
            return BadRequest(new
            {
                message = "Emergency access is allowed only from government hospitals."
            });
        }

        var now = DateTime.UtcNow;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var hasActiveEmergencyAccess = await _context.AccessRequests
            .Where(r =>
                r.DoctorId == doctor.UserId &&
                r.RecipientPatientId == request.PatientId &&
                r.WorkplaceId == request.WorkplaceId &&
                r.AccessType == AccessType.Emergency)
            .AnyAsync(r =>
                r.Access != null &&
                r.Access.ClosedAt == null &&
                (r.Access.ExpiresAt == null ||
                 r.Access.ExpiresAt > now));

        if (hasActiveEmergencyAccess)
        {
            return Conflict(new
            {
                message = "An active emergency access already exists."
            });
        }

        var emergencyRequest = new AccessRequest
        {
            DoctorId = doctor.UserId,
            RecipientPatientId = request.PatientId,
            WorkplaceId = request.WorkplaceId,

            AccessType = AccessType.Emergency,

            Decision = null,
            RespondedByUserId = null,
            DecidedAt = null,

            SentAt = now
        };

        _context.AccessRequests.Add(emergencyRequest);

        await _context.SaveChangesAsync();

        // Supersede pending normal requests for the same
        // doctor, patient and workplace.
        var pendingNormalRequests = await _context.AccessRequests
            .Where(r =>
                r.DoctorId == doctor.UserId &&
                r.RecipientPatientId == request.PatientId &&
                r.WorkplaceId == request.WorkplaceId &&
                r.AccessType == AccessType.Normal &&
                r.Decision == null &&
                r.SupersededByRequestId == null &&
                r.SentAt > now.AddHours(-RequestValidityHours) &&
                r.Access == null)
            .ToListAsync();

        foreach (var oldRequest in pendingNormalRequests)
        {
            oldRequest.SupersededByRequestId =
                emergencyRequest.RequestId;
        }

        var access = new Access
        {
            RequestId = emergencyRequest.RequestId,

            ValidityType = AccessValidityType.Emergency,

            StartAt = now,
            ExpiresAt = now.AddHours(EmergencyValidityHours),

            ClosedAt = null,
            ClosedByUserId = null,

            ExpiryProcessedAt = null
        };

        _context.Accesses.Add(access);

        await _context.SaveChangesAsync();

        var emergencyReview = new EmergencyReview
        {
            AccessId = access.AccessId,

            DoctorDeclaredAt = now,
            DeclarationVersion = DeclarationVersion,
            DeclarationText = DeclarationText,

            PatientResponse = null,
            RespondedAt = null,
            RespondedByUserId = null,

            EscalatedAt = null
        };

        _context.EmergencyReviews.Add(emergencyReview);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(new
        {
            message = "Emergency access granted successfully.",

            RequestId = emergencyRequest.RequestId,
            AccessId = access.AccessId,

            Status = "Active",
            AccessType = emergencyRequest.AccessType.ToString(),
            ValidityType = access.ValidityType.ToString(),

            StartAt = access.StartAt,
            ExpiresAt = access.ExpiresAt,

            PatientResponse = (string?)null
        });
    }


    // =========================================================
    // HELPER METHODS
    // =========================================================

    private async Task<(Doctor? Doctor, IActionResult? Error)>
        GetVerifiedDoctorAsync()
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdClaim, out var doctorUserId))
        {
            return (null, Unauthorized(new
            {
                message = "Invalid doctor identity."
            }));
        }

        var doctor = await _context.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == doctorUserId);

        if (doctor == null)
            return (null, Forbid());

        if (!doctor.IsVerified)
        {
            return (null, StatusCode(403, new
            {
                message = "Your doctor account has not been verified."
            }));
        }

        return (doctor, null);
    }


    private async Task<IActionResult?> ValidatePatientAndWorkplaceAsync(
        int doctorUserId,
        int patientUserId,
        int workplaceId)
    {
        if (doctorUserId == patientUserId)
        {
            return BadRequest(new
            {
                message = "You cannot request access to your own record."
            });
        }

        var patientExists = await _context.Patients
            .AnyAsync(p => p.UserId == patientUserId);

        if (!patientExists)
        {
            return NotFound(new
            {
                message = "Patient not found."
            });
        }

        var workplaceExists = await _context.Workplaces
            .AnyAsync(w => w.WorkplaceId == workplaceId);

        if (!workplaceExists)
        {
            return NotFound(new
            {
                message = "Workplace not found."
            });
        }

        var doctorWorksThere = await _context.Set<DoctorWorkplace>()
            .AnyAsync(dw =>
                dw.DoctorId == doctorUserId &&
                dw.WorkplaceId == workplaceId);

        if (!doctorWorksThere)
            return Forbid();

        return null;
    }



    private static string MaskName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return string.Empty;

        var parts = fullName.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        // Keep the first name visible.
        // Mask the remaining names.
        for (int i = 1; i < parts.Length; i++)
        {
            if (parts[i].Length > 1)
            {
                parts[i] = parts[i][0] +
                    new string('*', parts[i].Length - 1);
            }
        }

        return string.Join(" ", parts);
    }

}

