using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.Data.Configurations;

public class ExamExplanationConfiguration : IEntityTypeConfiguration<ExamExplanation>
{
    public void Configure(EntityTypeBuilder<ExamExplanation> builder)
    {
        builder.HasKey(x => x.ExamFileId);

        builder.Property(x => x.Language)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Disclaimer)
            .HasMaxLength(500);

        builder.Property(x => x.ContractVersion)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ModelVersion)
            .HasMaxLength(100);

        builder.Property(x => x.PromptVersion)
            .HasMaxLength(100);

        builder.Property(x => x.RespondedAt)
            .IsRequired();

        builder.HasOne(x => x.ExamFile)
            .WithOne(f => f.Explanation)
            .HasForeignKey<ExamExplanation>(x => x.ExamFileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
