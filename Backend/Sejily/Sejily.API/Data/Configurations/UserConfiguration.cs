using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums;

namespace Sejily.API.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        
        builder.Property(u => u.NationalID)
            .HasMaxLength(14)
            .IsFixedLength()
            .IsRequired();

        builder.HasIndex(u => new { u.NationalID, u.AccountType }).IsUnique();

        builder.Property(u => u.FullName).HasMaxLength(200).IsRequired();

        builder.Property(u => u.Address).HasMaxLength(500).IsRequired();

        // Development-only, deterministic accounts used to exercise access-request flows.
        // Password for both seeded users: SeedPass123!
        builder.HasData(
            new User
            {
                Id = 9001,
                UserName = "seed.doctor",
                NormalizedUserName = "SEED.DOCTOR",
                Email = "seed.doctor@sejily.local",
                NormalizedEmail = "SEED.DOCTOR@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-doctor-security-stamp-v1",
                ConcurrencyStamp = "seed-doctor-concurrency-stamp-v1",
                PhoneNumber = "01012345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "29001011234567",
                FullName = "Dr. Karim Hassan",
                Address = "12 Nile Street, Cairo",
                DateOfBirth = new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Doctor
            },
            new User
            {
                Id = 9002,
                UserName = "seed.patient",
                NormalizedUserName = "SEED.PATIENT",
                Email = "seed.patient@sejily.local",
                NormalizedEmail = "SEED.PATIENT@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-patient-security-stamp-v1",
                ConcurrencyStamp = "seed-patient-concurrency-stamp-v1",
                PhoneNumber = "01112345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "29802021234567",
                FullName = "Mona Ali",
                Address = "25 Tahrir Street, Cairo",
                DateOfBirth = new DateTime(1998, 2, 2, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Patient
            },
            new User
            {
                Id = 9003,
                UserName = "seed.doctor.sara",
                NormalizedUserName = "SEED.DOCTOR.SARA",
                Email = "seed.doctor.sara@sejily.local",
                NormalizedEmail = "SEED.DOCTOR.SARA@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-doctor-sara-security-stamp-v1",
                ConcurrencyStamp = "seed-doctor-sara-concurrency-stamp-v1",
                PhoneNumber = "01212345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "28703031234567",
                FullName = "Dr. Sara Mostafa",
                Address = "15 El Merghany Street, Heliopolis",
                DateOfBirth = new DateTime(1987, 3, 3, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Doctor
            },
            new User
            {
                Id = 9004,
                UserName = "seed.doctor.omar",
                NormalizedUserName = "SEED.DOCTOR.OMAR",
                Email = "seed.doctor.omar@sejily.local",
                NormalizedEmail = "SEED.DOCTOR.OMAR@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-doctor-omar-security-stamp-v1",
                ConcurrencyStamp = "seed-doctor-omar-concurrency-stamp-v1",
                PhoneNumber = "01512345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "28504041234567",
                FullName = "Dr. Omar Nabil",
                Address = "8 Lebanon Street, Mohandessin",
                DateOfBirth = new DateTime(1985, 4, 4, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Doctor
            },
            new User
            {
                Id = 9005,
                UserName = "seed.patient.youssef",
                NormalizedUserName = "SEED.PATIENT.YOUSSEF",
                Email = "seed.patient.youssef@sejily.local",
                NormalizedEmail = "SEED.PATIENT.YOUSSEF@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-patient-youssef-security-stamp-v1",
                ConcurrencyStamp = "seed-patient-youssef-concurrency-stamp-v1",
                PhoneNumber = "01022345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "29505051234567",
                FullName = "Youssef Adel",
                Address = "9 Mostafa El Nahas Street, Nasr City",
                DateOfBirth = new DateTime(1995, 5, 5, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Patient
            },
            new User
            {
                Id = 9006,
                UserName = "seed.patient.nour",
                NormalizedUserName = "SEED.PATIENT.NOUR",
                Email = "seed.patient.nour@sejily.local",
                NormalizedEmail = "SEED.PATIENT.NOUR@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-patient-nour-security-stamp-v1",
                ConcurrencyStamp = "seed-patient-nour-concurrency-stamp-v1",
                PhoneNumber = "01122345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "29606061234567",
                FullName = "Nour Khaled",
                Address = "14 Sudan Street, Dokki",
                DateOfBirth = new DateTime(1996, 6, 6, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Patient
            },
            new User
            {
                Id = 9007,
                UserName = "seed.patient.layla",
                NormalizedUserName = "SEED.PATIENT.LAYLA",
                Email = "seed.patient.layla@sejily.local",
                NormalizedEmail = "SEED.PATIENT.LAYLA@SEJILY.LOCAL",
                EmailConfirmed = true,
                PasswordHash = "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==",
                SecurityStamp = "seed-patient-layla-security-stamp-v1",
                ConcurrencyStamp = "seed-patient-layla-concurrency-stamp-v1",
                PhoneNumber = "01222345678",
                PhoneNumberConfirmed = true,
                TwoFactorEnabled = false,
                LockoutEnabled = false,
                AccessFailedCount = 0,
                NationalID = "29707071234567",
                FullName = "Layla Samir",
                Address = "3 El Batal Ahmed Abdel Aziz Street, Mohandessin",
                DateOfBirth = new DateTime(1997, 7, 7, 0, 0, 0, DateTimeKind.Utc),
                AccountType = AccountType.Patient
            });
    }
}
