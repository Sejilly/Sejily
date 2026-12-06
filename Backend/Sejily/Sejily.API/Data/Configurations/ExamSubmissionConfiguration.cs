using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations
{
    public class ExamSubmissionConfiguration
        : IEntityTypeConfiguration<ExamSubmission>
    {
        public void Configure(EntityTypeBuilder<ExamSubmission> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.ReportType)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(e => e.CreatedAt)
                .IsRequired();

            builder.Property(e => e.SubmittedAt)
                .IsRequired(false);

            // Patient relationship
            builder.HasOne(e => e.Patient)
                .WithMany(p => p.ExamSubmissions)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor relationship
            builder.HasOne(e => e.Doctor)
                .WithMany(d => d.ExamSubmissions)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Workplace relationship
            builder.HasOne(e => e.Workplace)
                .WithMany(w => w.ExamSubmissions)
                .HasForeignKey(e => e.WorkplaceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(e => e.PatientId);

            builder.HasIndex(e => e.DoctorId);

            builder.HasIndex(e => e.WorkplaceId);
        }
    }
}