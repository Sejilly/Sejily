using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations;

public class RadiologyResultConfiguration : IEntityTypeConfiguration<RadiologyResult>
{
    public void Configure(EntityTypeBuilder<RadiologyResult> builder)
    {
        builder.HasKey(x => x.ExamFileId);

        builder.Property(x => x.Modality)
            .HasMaxLength(50);

        builder.Property(x => x.BodyPart)
            .HasMaxLength(200);

        builder.HasOne(x => x.ExamFile)
            .WithOne(f => f.RadiologyResult)
            .HasForeignKey<RadiologyResult>(x => x.ExamFileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
