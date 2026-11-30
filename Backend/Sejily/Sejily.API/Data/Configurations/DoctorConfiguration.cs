using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.HasKey(doctor => doctor.UserId);
        
        builder.Property(d => d.SyndicateCardNumber)
            .HasMaxLength(100)
            .IsRequired();
        
        builder.Property(d => d.MedicalLicenseNumber)
            .HasMaxLength(100)
            .IsRequired();
        
        builder.Property(d => d.Specialization)
            .HasMaxLength(150)
            .IsRequired();
        
        builder.HasIndex(d => d.SyndicateCardNumber)
            .IsUnique();
        
        builder.HasIndex(d => d.MedicalLicenseNumber)
            .IsUnique();
        
        builder.HasOne(d => d.User)
            .WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(d => d.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(
            new Doctor
            {
                UserId = 9001,
                SyndicateCardNumber = "SYN-SEED-9001",
                MedicalLicenseNumber = "LIC-SEED-9001",
                Specialization = "Internal Medicine",
                IsVerified = true,
                VerifiedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Doctor
            {
                UserId = 9003,
                SyndicateCardNumber = "SYN-SEED-9003",
                MedicalLicenseNumber = "LIC-SEED-9003",
                Specialization = "Pediatrics",
                IsVerified = true,
                VerifiedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
            },
            new Doctor
            {
                UserId = 9004,
                SyndicateCardNumber = "SYN-SEED-9004",
                MedicalLicenseNumber = "LIC-SEED-9004",
                Specialization = "Cardiology",
                IsVerified = true,
                VerifiedAt = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc)
            });
    }
}
