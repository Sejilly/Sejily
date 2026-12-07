
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Sejily.API.DTOs.CenterExams
{
    public class CreateExamSubmissionDto
    {
        [Required]
        [RegularExpression(@"^\d{14}$")]
        public string NationalId { get; set; } = null!;

        [Required]
        public int WorkplaceId { get; set; }

        [Required]
        [MinLength(1)]
        [MaxLength(5)]
        public List<ExamFileUploadDto> Files { get; set; } = new();
    }
}
