using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sejily.API.Migrations
{
    /// <inheritdoc />
    public partial class F7_Schema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExamFileId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SubmissionId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiExtractionResponseJson",
                table: "ExamFiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiJobId",
                table: "ExamFiles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AiRequestId",
                table: "ExamFiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContractVersion",
                table: "ExamFiles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DictionaryVersion",
                table: "ExamFiles",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentLanguage",
                table: "ExamFiles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Explainable",
                table: "ExamFiles",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ExplanationInProgress",
                table: "ExamFiles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExplanationStartedAt",
                table: "ExamFiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtractionMethod",
                table: "ExamFiles",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtractionModelVersion",
                table: "ExamFiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExtractionPromptVersion",
                table: "ExamFiles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OcrText",
                table: "ExamFiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PageCount",
                table: "ExamFiles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessedAt",
                table: "ExamFiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProcessingAttemptCount",
                table: "ExamFiles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "QualityScore",
                table: "ExamFiles",
                type: "decimal(5,4)",
                precision: 5,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReportDate",
                table: "ExamFiles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WarningsJson",
                table: "ExamFiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "RequestId",
                table: "AuditLogs",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<Guid>(
                name: "CorrelationId",
                table: "AuditLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ExamExplanations",
                columns: table => new
                {
                    ExamFileId = table.Column<int>(type: "int", nullable: false),
                    AiRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExplanationsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OverallSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Disclaimer = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ContractVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PromptVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AiResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RespondedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GeneratedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamExplanations", x => x.ExamFileId);
                    table.ForeignKey(
                        name: "FK_ExamExplanations_ExamFiles_ExamFileId",
                        column: x => x.ExamFileId,
                        principalTable: "ExamFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LabObservations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamFileId = table.Column<int>(type: "int", nullable: false),
                    PatientId = table.Column<int>(type: "int", nullable: false),
                    TestId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NameOriginal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ValueNumeric = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    ValueText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UnitOriginal = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ValueStd = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    UnitStd = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RefRangeText = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    RefLow = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    RefHigh = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Flag = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "date", nullable: false),
                    Grounded = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabObservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabObservations_ExamFiles_ExamFileId",
                        column: x => x.ExamFileId,
                        principalTable: "ExamFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RadiologyResults",
                columns: table => new
                {
                    ExamFileId = table.Column<int>(type: "int", nullable: false),
                    Modality = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyPart = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Findings = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Impression = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadiologyResults", x => x.ExamFileId);
                    table.ForeignKey(
                        name: "FK_RadiologyResults_ExamFiles_ExamFileId",
                        column: x => x.ExamFileId,
                        principalTable: "ExamFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ExamFileId",
                table: "Notifications",
                column: "ExamFileId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_SubmissionId",
                table: "Notifications",
                column: "SubmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_CorrelationId_OccurredAt",
                table: "AuditLogs",
                columns: new[] { "CorrelationId", "OccurredAt" },
                filter: "[CorrelationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LabObservations_ExamFileId",
                table: "LabObservations",
                column: "ExamFileId");

            migrationBuilder.CreateIndex(
                name: "IX_LabObservations_PatientId_TestId_EffectiveDate",
                table: "LabObservations",
                columns: new[] { "PatientId", "TestId", "EffectiveDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_ExamFiles_ExamFileId",
                table: "Notifications",
                column: "ExamFileId",
                principalTable: "ExamFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_ExamSubmissions_SubmissionId",
                table: "Notifications",
                column: "SubmissionId",
                principalTable: "ExamSubmissions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_ExamFiles_ExamFileId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_ExamSubmissions_SubmissionId",
                table: "Notifications");

            migrationBuilder.DropTable(
                name: "ExamExplanations");

            migrationBuilder.DropTable(
                name: "LabObservations");

            migrationBuilder.DropTable(
                name: "RadiologyResults");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_ExamFileId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_SubmissionId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_CorrelationId_OccurredAt",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "ExamFileId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "SubmissionId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "AiExtractionResponseJson",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "AiJobId",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "AiRequestId",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ContractVersion",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "DictionaryVersion",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "DocumentLanguage",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "Explainable",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ExplanationInProgress",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ExplanationStartedAt",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ExtractionMethod",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ExtractionModelVersion",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ExtractionPromptVersion",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "OcrText",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "PageCount",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ProcessedAt",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ProcessingAttemptCount",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "QualityScore",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "ReportDate",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "WarningsJson",
                table: "ExamFiles");

            migrationBuilder.DropColumn(
                name: "CorrelationId",
                table: "AuditLogs");

            migrationBuilder.AlterColumn<int>(
                name: "RequestId",
                table: "AuditLogs",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
