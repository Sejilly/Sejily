using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sejily.API.Migrations
{
    /// <inheritdoc />
    public partial class AddDevelopmentReferenceSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Test data only: skipped outside the Development environment.
            if (!Sejily.API.Data.DevelopmentSeedGuard.ShouldSeed())
            {
                return;
            }

            migrationBuilder.InsertData(
                table: "AspNetUsers",
                columns: new[] { "Id", "AccessFailedCount", "AccountType", "Address", "ConcurrencyStamp", "DateOfBirth", "Email", "EmailConfirmed", "FullName", "LockoutEnabled", "LockoutEnd", "NationalID", "NormalizedEmail", "NormalizedUserName", "PasswordHash", "PhoneNumber", "PhoneNumberConfirmed", "SecurityStamp", "TwoFactorEnabled", "UserName" },
                values: new object[,]
                {
                    { 9001, 0, 1, "12 Nile Street, Cairo", "seed-doctor-concurrency-stamp-v1", new DateTime(1990, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "seed.doctor@sejily.local", true, "Dr. Karim Hassan", false, null, "29001011234567", "SEED.DOCTOR@SEJILY.LOCAL", "SEED.DOCTOR", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01012345678", true, "seed-doctor-security-stamp-v1", false, "seed.doctor" },
                    { 9002, 0, 0, "25 Tahrir Street, Cairo", "seed-patient-concurrency-stamp-v1", new DateTime(1998, 2, 2, 0, 0, 0, 0, DateTimeKind.Utc), "seed.patient@sejily.local", true, "Mona Ali", false, null, "29802021234567", "SEED.PATIENT@SEJILY.LOCAL", "SEED.PATIENT", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01112345678", true, "seed-patient-security-stamp-v1", false, "seed.patient" }
                });

            migrationBuilder.InsertData(
                table: "Workplaces",
                columns: new[] { "WorkplaceId", "Address", "LicenseNumber", "Name", "Type" },
                values: new object[,]
                {
                    { 9101, "1 Kasr El Ainy Street, Cairo", "GOV-SEED-9101", "Sejily General Hospital", 1 },
                    { 9102, "20 Abbas El Akkad Street, Nasr City", "PRI-SEED-9102", "Sejily Care Clinic", 3 }
                });

            migrationBuilder.InsertData(
                table: "Doctors",
                columns: new[] { "UserId", "IsVerified", "MedicalLicenseNumber", "Specialization", "SyndicateCardNumber", "VerifiedAt" },
                values: new object[] { 9001, true, "LIC-SEED-9001", "Internal Medicine", "SYN-SEED-9001", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.InsertData(
                table: "Patients",
                columns: new[] { "UserId", "BloodType", "HealthCardNumber", "PatientEntryMedications" },
                values: new object[] { 9002, 6, "HC-SEED-9002", "[]" });

            migrationBuilder.InsertData(
                table: "DoctorWorkplace",
                columns: new[] { "DoctorId", "WorkplaceId", "IsPrimary", "JoinedAt" },
                values: new object[,]
                {
                    { 9001, 9101, true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9001, 9102, false, new DateTime(2026, 2, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Test data only: skipped outside the Development environment.
            if (!Sejily.API.Data.DevelopmentSeedGuard.ShouldSeed())
            {
                return;
            }

            migrationBuilder.DeleteData(
                table: "DoctorWorkplace",
                keyColumns: new[] { "DoctorId", "WorkplaceId" },
                keyValues: new object[] { 9001, 9101 });

            migrationBuilder.DeleteData(
                table: "DoctorWorkplace",
                keyColumns: new[] { "DoctorId", "WorkplaceId" },
                keyValues: new object[] { 9001, 9102 });

            migrationBuilder.DeleteData(
                table: "Patients",
                keyColumn: "UserId",
                keyValue: 9002);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9002);

            migrationBuilder.DeleteData(
                table: "Doctors",
                keyColumn: "UserId",
                keyValue: 9001);

            migrationBuilder.DeleteData(
                table: "Workplaces",
                keyColumn: "WorkplaceId",
                keyValue: 9101);

            migrationBuilder.DeleteData(
                table: "Workplaces",
                keyColumn: "WorkplaceId",
                keyValue: 9102);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9001);
        }
    }
}
