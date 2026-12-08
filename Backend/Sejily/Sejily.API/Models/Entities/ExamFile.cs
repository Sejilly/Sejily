using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Models.Entities
{
    public partial class ExamFile
    {
        public int Id { get; set; }

        public int SubmissionId { get; set; }

        // Exam information
        public string ExamName { get; set; } = null!;

        public DateTime ProcedureDate { get; set; }

        // Used mainly for radiology exams
        public string? BodyPartEntered { get; set; }

        // File information
        public string OriginalFileName { get; set; } = null!;

        public string FileRef { get; set; } = null!;

        public string FileHash { get; set; } = null!;

        public long FileSize { get; set; }

        // Patient verification
        public ExamVerificationStatus VerificationStatus { get; set; }
            = ExamVerificationStatus.Draft;

        public DateTime? SentAt { get; set; }

        public DateTime? AddedToRecordAt { get; set; }

        // Set when the patient (or the expiry worker) makes the verification final.
        public DateTime? VerificationDecidedAt { get; set; }

        // Protects the per-file decision from concurrent patient requests and the expiry worker.
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // AI processing
        public ExamProcessingStatus ProcessingStatus { get; set; }
            = ExamProcessingStatus.NotStarted;

        // Will be linked to F5 later
        public int? LinkedOrderId { get; set; }

        // AI extraction results
        public string? AiJobId { get; set; }

        public Guid? AiRequestId { get; set; }

        public int ProcessingAttemptCount { get; set; }

        // Retries caused by network errors, 429/503 on submit and a lost job.
        // They have their own budget and do not use up ProcessingAttemptCount.
        public int TransientRetryCount { get; set; }

        // Raw OCR text: stored only, never returned by an API or logged
        public string? OcrText { get; set; }

        public string? ExtractionMethod { get; set; }

        public string? DocumentLanguage { get; set; }

        public int? PageCount { get; set; }

        public decimal? QualityScore { get; set; }

        // The procedure date written in the report, if it could be read
        public DateTime? ReportDate { get; set; }

        public string? DictionaryVersion { get; set; }

        public string? ContractVersion { get; set; }

        public string? ExtractionModelVersion { get; set; }

        public string? ExtractionPromptVersion { get; set; }

        public string? WarningsJson { get; set; }

        public string? AiExtractionResponseJson { get; set; }

        public DateTime? ProcessedAt { get; set; }

        // Explanation claim; released after every explain attempt
        public bool ExplanationInProgress { get; set; }

        public DateTime? ExplanationStartedAt { get; set; }

        // The AI "explainable" value of the last extraction; null = not processed yet
        public bool? Explainable { get; set; }

        // Navigation Property
        public ExamSubmission Submission { get; set; } = null!;

        public ICollection<LabObservation> Observations { get; set; }
            = new List<LabObservation>();

        public RadiologyResult? RadiologyResult { get; set; }

        public ExamExplanation? Explanation { get; set; }
    }
}
