using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations
{
    public class ExamFileConfiguration
        : IEntityTypeConfiguration<ExamFile>
    {
        public void Configure(EntityTypeBuilder<ExamFile> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.ExamName)
                .HasMaxLength(200)
                .IsRequired();

            builder.Property(e => e.ProcedureDate)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(e => e.BodyPartEntered)
                .HasMaxLength(200)
                .IsRequired(false);

            builder.Property(e => e.OriginalFileName)
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(e => e.FileRef)
                .HasMaxLength(500)
                .IsRequired();

            builder.Property(e => e.FileHash)
                .HasMaxLength(64)
                .IsRequired();

            builder.Property(e => e.FileSize)
                .IsRequired();

            builder.Property(e => e.VerificationStatus)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(e => e.RowVersion)
                .IsRowVersion();

            builder.Property(e => e.ProcessingStatus)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(e => e.LinkedOrderId)
                .IsRequired(false);

            // Submission relationship
            builder.HasOne(e => e.Submission)
                .WithMany(s => s.Files)
                .HasForeignKey(e => e.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(e => e.SubmissionId);

            builder.HasIndex(e => e.FileHash);

            // Used by the expiry worker. The exact deadline is still checked in the aggregate.
            builder.HasIndex(e => new { e.VerificationStatus, e.SentAt });

            // AI extraction columns
            builder.Property(e => e.AiJobId)
                .HasMaxLength(200);

            builder.Property(e => e.ProcessingAttemptCount)
                .HasDefaultValue(0);

            builder.Property(e => e.TransientRetryCount)
                .HasDefaultValue(0);

            builder.Property(e => e.ExtractionMethod)
                .HasMaxLength(50);

            builder.Property(e => e.DocumentLanguage)
                .HasMaxLength(20);

            builder.Property(e => e.QualityScore)
                .HasPrecision(5, 4);

            // A calendar date, like ProcedureDate; not a moment in time
            builder.Property(e => e.ReportDate)
                .HasColumnType("date");

            builder.Property(e => e.DictionaryVersion)
                .HasMaxLength(50);

            builder.Property(e => e.ContractVersion)
                .HasMaxLength(20);

            builder.Property(e => e.ExtractionModelVersion)
                .HasMaxLength(100);

            builder.Property(e => e.ExtractionPromptVersion)
                .HasMaxLength(100);

            builder.Property(e => e.ExplanationInProgress)
                .HasDefaultValue(false);

            // Results
            builder.HasMany(e => e.Observations)
                .WithOne(o => o.ExamFile)
                .HasForeignKey(o => o.ExamFileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.RadiologyResult)
                .WithOne(r => r.ExamFile)
                .HasForeignKey<RadiologyResult>(r => r.ExamFileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.Explanation)
                .WithOne(x => x.ExamFile)
                .HasForeignKey<ExamExplanation>(x => x.ExamFileId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
