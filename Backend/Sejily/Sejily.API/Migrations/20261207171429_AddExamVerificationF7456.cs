using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sejily.API.Migrations;

public partial class AddExamVerificationF7456 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "VerificationDecidedAt",
            table: "ExamFiles",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<byte[]>(
            name: "RowVersion",
            table: "ExamFiles",
            type: "rowversion",
            rowVersion: true,
            nullable: false,
            defaultValue: new byte[0]);

        migrationBuilder.CreateIndex(
            name: "IX_ExamFiles_VerificationStatus_SentAt",
            table: "ExamFiles",
            columns: new[] { "VerificationStatus", "SentAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_ExamFiles_VerificationStatus_SentAt", table: "ExamFiles");
        migrationBuilder.DropColumn(name: "VerificationDecidedAt", table: "ExamFiles");
        migrationBuilder.DropColumn(name: "RowVersion", table: "ExamFiles");
    }
}
