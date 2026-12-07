using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations;

public class LabObservationConfiguration : IEntityTypeConfiguration<LabObservation>
{
    public void Configure(EntityTypeBuilder<LabObservation> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TestId)
            .HasMaxLength(100);

        builder.Property(x => x.NameOriginal)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.ValueNumeric)
            .HasPrecision(18, 6);

        builder.Property(x => x.ValueText)
            .HasMaxLength(500);

        builder.Property(x => x.UnitOriginal)
            .HasMaxLength(100);

        builder.Property(x => x.ValueStd)
            .HasPrecision(18, 6);

        builder.Property(x => x.UnitStd)
            .HasMaxLength(100);

        builder.Property(x => x.RefRangeText)
            .HasMaxLength(255);

        builder.Property(x => x.RefLow)
            .HasPrecision(18, 6);

        builder.Property(x => x.RefHigh)
            .HasPrecision(18, 6);

        builder.Property(x => x.Flag)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // A calendar date, like ProcedureDate; not a moment in time
        builder.Property(x => x.EffectiveDate)
            .HasColumnType("date")
            .IsRequired();

        builder.HasOne(x => x.ExamFile)
            .WithMany(f => f.Observations)
            .HasForeignKey(x => x.ExamFileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.PatientId, x.TestId, x.EffectiveDate });
    }
}
