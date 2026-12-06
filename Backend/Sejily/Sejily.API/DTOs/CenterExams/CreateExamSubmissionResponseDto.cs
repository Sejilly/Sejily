namespace Sejily.API.DTOs.CenterExams
{
    public class CreateExamSubmissionResponseDto
    {
        public int SubmissionId { get; set; }

        public string Status { get; set; } = null!;

        public ExamPatientInfoDto Patient { get; set; } = null!;

        public List<UploadedExamFileDto> Files { get; set; }
            = new List<UploadedExamFileDto>();
    }
}