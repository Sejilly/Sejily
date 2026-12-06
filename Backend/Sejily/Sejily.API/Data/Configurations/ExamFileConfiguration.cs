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
        }
    }
}