using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sejily.API.Migrations
{
    /// <inheritdoc />
    public partial class Feature6Integration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_EmergencyReviews_Response_RespondedAt",
                table: "EmergencyReviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccessRequests_Decision_DecidedAt",
                table: "AccessRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Accesses_Permanent_Expiry",
                table: "Accesses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmergencyReviews_Response_RespondedAt",
                table: "EmergencyReviews",
                sql: "(PatientResponse IS NULL AND RespondedAt IS NULL)\nOR\n(PatientResponse IS NOT NULL AND RespondedAt IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccessRequests_Decision_DecidedAt",
                table: "AccessRequests",
                sql: "(Decision IS NULL AND DecidedAt IS NULL)\nOR\n(Decision IS NOT NULL AND DecidedAt IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accesses_Permanent_Expiry",
                table: "Accesses",
                sql: "(ValidityType = 'Permanent' AND ExpiresAt IS NULL)\nOR\n(ValidityType <> 'Permanent' AND ExpiresAt IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_EmergencyReviews_Response_RespondedAt",
                table: "EmergencyReviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AccessRequests_Decision_DecidedAt",
                table: "AccessRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Accesses_Permanent_Expiry",
                table: "Accesses");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EmergencyReviews_Response_RespondedAt",
                table: "EmergencyReviews",
                sql: "(PatientResponse IS NULL AND RespondedAt IS NULL)\r\nOR\r\n(PatientResponse IS NOT NULL AND RespondedAt IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AccessRequests_Decision_DecidedAt",
                table: "AccessRequests",
                sql: "(Decision IS NULL AND DecidedAt IS NULL)\r\nOR\r\n(Decision IS NOT NULL AND DecidedAt IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accesses_Permanent_Expiry",
                table: "Accesses",
                sql: "(ValidityType = 'Permanent' AND ExpiresAt IS NULL)\r\nOR\r\n(ValidityType <> 'Permanent' AND ExpiresAt IS NOT NULL)");
        }
    }
}
