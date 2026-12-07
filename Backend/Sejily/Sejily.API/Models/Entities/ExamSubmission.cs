using Sejily.API.Models.Enums;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Models.Entities
{
    public class ExamSubmission
    {
        public int Id { get; set; }

        // Patient receiving the exams
        public int PatientId { get; set; }

        // Doctor who created the submission
        public int DoctorId { get; set; }

        // Medical center / workplace
        public int WorkplaceId { get; set; }

        // Determined by the doctor's specialization
        public ExamReportType ReportType { get; set; }

        public ExamSubmissionStatus Status { get; set; }
            = ExamSubmissionStatus.Draft;

        public DateTime CreatedAt { get; set; }

        public DateTime? SubmittedAt { get; set; }

        // Navigation Properties
        public Patient Patient { get; set; } = null!;

        public Doctor Doctor { get; set; } = null!;

        public Workplace Workplace { get; set; } = null!;

        public ICollection<ExamFile> Files { get; set; }
            = new List<ExamFile>();
    }
}