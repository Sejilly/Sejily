using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums;

namespace Sejily.API.Data.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {

        builder.HasKey(p => p.UserId);

        builder.Property(p => p.HealthCardNumber).HasMaxLength(50);

        builder.HasIndex(p => p.HealthCardNumber).IsUnique().HasFilter("[HealthCardNumber] IS NOT NULL");

        builder.HasOne(p => p.User)
            .WithOne(u => u.Patient)
            .HasForeignKey<Patient>(p => p.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(patient => patient.Diseases)
            .WithOne(patientDisease => patientDisease.Patient);

        builder.HasData(
            new Patient { UserId = 9002, HealthCardNumber = "HC-SEED-9002", BloodType = BloodType.O_Positive },
            new Patient { UserId = 9005, HealthCardNumber = "HC-SEED-9005", BloodType = BloodType.A_Positive },
            new Patient { UserId = 9006, HealthCardNumber = "HC-SEED-9006", BloodType = BloodType.B_Negative },
            new Patient { UserId = 9007, HealthCardNumber = "HC-SEED-9007", BloodType = BloodType.AB_Positive });
    }
}
