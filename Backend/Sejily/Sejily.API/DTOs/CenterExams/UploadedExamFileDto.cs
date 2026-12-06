namespace Sejily.API.DTOs.CenterExams
{
    public class UploadedExamFileDto
    {
        public int FileId { get; set; }

        public string ExamName { get; set; } = null!;

        public DateTime ProcedureDate { get; set; }

        public string OriginalFileName { get; set; } = null!;

        public string? BodyPart { get; set; }
    }
}