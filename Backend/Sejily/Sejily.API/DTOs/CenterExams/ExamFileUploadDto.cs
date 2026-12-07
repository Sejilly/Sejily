using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Sejily.API.DTOs.CenterExams
{
    public class ExamFileUploadDto
    {
        [Required]
        public IFormFile File { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public string ExamName { get; set; } = null!;

        [Required]
        public DateTime ProcedureDate { get; set; }

        [MaxLength(200)]
        public string? BodyPart { get; set; }
    }
}