using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations;

public sealed class ExamNotificationOutboxConfiguration : IEntityTypeConfiguration<ExamNotificationOutbox>
{
    public void Configure(EntityTypeBuilder<ExamNotificationOutbox> builder)
    {
        builder.ToTable("ExamNotificationOutbox");
        builder.HasKey(x => x.OutboxId);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.OccurredAt).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.RecipientUser).WithMany().HasForeignKey(x => x.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SubjectPatient).WithMany().HasForeignKey(x => x.SubjectPatientId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Submission).WithMany().HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ExamFile).WithMany().HasForeignKey(x => x.ExamFileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
    }
}
