namespace Sejily.API.Models.Enums.AuditLog;

// Stored as string. Add new values as new features arrive.
public enum AuditAction
{
    RequestSent = 1,
    RequestAccepted = 2,
    RequestRejected = 3,
    RejectionUndone = 4,
    RequestExpired = 5,
    RequestSuperseded = 6,
    EmergencyAccessGranted = 7,
    EmergencyConfirmed = 8,
    EmergencyDenied = 9,
    EmergencyDenialUndone = 10,
    EmergencyNoResponse = 11,
    EmergencyEscalated = 12,
    AccessClosed = 13,
    AccessExtended = 14,
    AccessExpired = 15,
    RecordViewed = 16,
    RejectionFinalized = 17,
    AccessEndDateChanged = 18,

    // F7 exam processing (the AI extraction workflow)
    ExamProcessingStarted = 19,
    ExamProcessingAttemptFailed = 20,
    ExamProcessingCompleted = 21,
    ExamProcessingLowConfidence = 22,
    ExamProcessingFailed = 23,

    // F7 exam explanation (the explain endpoint)
    ExamExplanationGenerated = 24,
    ExamExplanationInsufficientData = 25,
    ExamExplanationFailed = 26,

    // F7 patient verification and record access
    ExamFileVerified = 27,
    ExamFileRejected = 28,
    ExamFileVerificationExpired = 29,
    ExamFilePdfDownloaded = 30
}
