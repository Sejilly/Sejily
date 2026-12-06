using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Models.Entities
{
    public class ExamFile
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

        // AI processing
        public ExamProcessingStatus ProcessingStatus { get; set; }
            = ExamProcessingStatus.NotStarted;

        // Will be linked to F5 later
        public int? LinkedOrderId { get; set; }

        // Navigation Property
        public ExamSubmission Submission { get; set; } = null!;
    }
}