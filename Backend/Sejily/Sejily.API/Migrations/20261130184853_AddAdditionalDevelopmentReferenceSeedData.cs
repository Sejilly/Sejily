using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Sejily.API.Migrations
{
    /// <inheritdoc />
    public partial class AddAdditionalDevelopmentReferenceSeedData : Migration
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
                    { 9003, 0, 1, "15 El Merghany Street, Heliopolis", "seed-doctor-sara-concurrency-stamp-v1", new DateTime(1987, 3, 3, 0, 0, 0, 0, DateTimeKind.Utc), "seed.doctor.sara@sejily.local", true, "Dr. Sara Mostafa", false, null, "28703031234567", "SEED.DOCTOR.SARA@SEJILY.LOCAL", "SEED.DOCTOR.SARA", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01212345678", true, "seed-doctor-sara-security-stamp-v1", false, "seed.doctor.sara" },
                    { 9004, 0, 1, "8 Lebanon Street, Mohandessin", "seed-doctor-omar-concurrency-stamp-v1", new DateTime(1985, 4, 4, 0, 0, 0, 0, DateTimeKind.Utc), "seed.doctor.omar@sejily.local", true, "Dr. Omar Nabil", false, null, "28504041234567", "SEED.DOCTOR.OMAR@SEJILY.LOCAL", "SEED.DOCTOR.OMAR", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01512345678", true, "seed-doctor-omar-security-stamp-v1", false, "seed.doctor.omar" },
                    { 9005, 0, 0, "9 Mostafa El Nahas Street, Nasr City", "seed-patient-youssef-concurrency-stamp-v1", new DateTime(1995, 5, 5, 0, 0, 0, 0, DateTimeKind.Utc), "seed.patient.youssef@sejily.local", true, "Youssef Adel", false, null, "29505051234567", "SEED.PATIENT.YOUSSEF@SEJILY.LOCAL", "SEED.PATIENT.YOUSSEF", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01022345678", true, "seed-patient-youssef-security-stamp-v1", false, "seed.patient.youssef" },
                    { 9006, 0, 0, "14 Sudan Street, Dokki", "seed-patient-nour-concurrency-stamp-v1", new DateTime(1996, 6, 6, 0, 0, 0, 0, DateTimeKind.Utc), "seed.patient.nour@sejily.local", true, "Nour Khaled", false, null, "29606061234567", "SEED.PATIENT.NOUR@SEJILY.LOCAL", "SEED.PATIENT.NOUR", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01122345678", true, "seed-patient-nour-security-stamp-v1", false, "seed.patient.nour" },
                    { 9007, 0, 0, "3 El Batal Ahmed Abdel Aziz Street, Mohandessin", "seed-patient-layla-concurrency-stamp-v1", new DateTime(1997, 7, 7, 0, 0, 0, 0, DateTimeKind.Utc), "seed.patient.layla@sejily.local", true, "Layla Samir", false, null, "29707071234567", "SEED.PATIENT.LAYLA@SEJILY.LOCAL", "SEED.PATIENT.LAYLA", "AQAAAAIAAYagAAAAEPCoH/HUgewsH4OxDfnnSLAyEBcAbdewqKdT2OgR12y/mpBYF/XYXLhWyoIqYg9Mjw==", "01222345678", true, "seed-patient-layla-security-stamp-v1", false, "seed.patient.layla" }
                });

            migrationBuilder.InsertData(
                table: "Workplaces",
                columns: new[] { "WorkplaceId", "Address", "LicenseNumber", "Name", "Type" },
                values: new object[,]
                {
                    { 9103, "7 Mostafa Kamel Street, Heliopolis", "MED-SEED-9103", "Sejily Children Medical Center", 4 },
                    { 9104, "44 El Thawra Street, Heliopolis", "PRI-SEED-9104", "Sejily Heart Clinic", 3 }
                });

            migrationBuilder.InsertData(
                table: "Doctors",
                columns: new[] { "UserId", "IsVerified", "MedicalLicenseNumber", "Specialization", "SyndicateCardNumber", "VerifiedAt" },
                values: new object[,]
                {
                    { 9003, true, "LIC-SEED-9003", "Pediatrics", "SYN-SEED-9003", new DateTime(2026, 1, 2, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9004, true, "LIC-SEED-9004", "Cardiology", "SYN-SEED-9004", new DateTime(2026, 1, 3, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "Patients",
                columns: new[] { "UserId", "BloodType", "HealthCardNumber", "PatientEntryMedications" },
                values: new object[,]
                {
                    { 9005, 0, "HC-SEED-9005", "[]" },
                    { 9006, 3, "HC-SEED-9006", "[]" },
                    { 9007, 4, "HC-SEED-9007", "[]" }
                });

            migrationBuilder.InsertData(
                table: "DoctorWorkplace",
                columns: new[] { "DoctorId", "WorkplaceId", "IsPrimary", "JoinedAt" },
                values: new object[,]
                {
                    { 9003, 9101, false, new DateTime(2026, 2, 5, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9003, 9103, true, new DateTime(2026, 1, 5, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9004, 9102, false, new DateTime(2026, 2, 10, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 9004, 9104, true, new DateTime(2026, 1, 10, 0, 0, 0, 0, DateTimeKind.Utc) }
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
                keyValues: new object[] { 9003, 9101 });

            migrationBuilder.DeleteData(
                table: "DoctorWorkplace",
                keyColumns: new[] { "DoctorId", "WorkplaceId" },
                keyValues: new object[] { 9003, 9103 });

            migrationBuilder.DeleteData(
                table: "DoctorWorkplace",
                keyColumns: new[] { "DoctorId", "WorkplaceId" },
                keyValues: new object[] { 9004, 9102 });

            migrationBuilder.DeleteData(
                table: "DoctorWorkplace",
                keyColumns: new[] { "DoctorId", "WorkplaceId" },
                keyValues: new object[] { 9004, 9104 });

            migrationBuilder.DeleteData(
                table: "Patients",
                keyColumn: "UserId",
                keyValue: 9005);

            migrationBuilder.DeleteData(
                table: "Patients",
                keyColumn: "UserId",
                keyValue: 9006);

            migrationBuilder.DeleteData(
                table: "Patients",
                keyColumn: "UserId",
                keyValue: 9007);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9005);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9006);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9007);

            migrationBuilder.DeleteData(
                table: "Doctors",
                keyColumn: "UserId",
                keyValue: 9003);

            migrationBuilder.DeleteData(
                table: "Doctors",
                keyColumn: "UserId",
                keyValue: 9004);

            migrationBuilder.DeleteData(
                table: "Workplaces",
                keyColumn: "WorkplaceId",
                keyValue: 9103);

            migrationBuilder.DeleteData(
                table: "Workplaces",
                keyColumn: "WorkplaceId",
                keyValue: 9104);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9003);

            migrationBuilder.DeleteData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: 9004);
        }
    }
}
